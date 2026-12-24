# Smart Food Box — Backend API

Backend for **Smart Food Box**, a multidisciplinary IoT project that monitors food storage
conditions in real time, estimates remaining shelf life with bioengineering-based spoilage
models, and alerts users through a mobile app.

This repository contains the **.NET 10 Web API**: it ingests sensor telemetry over MQTT,
stores it in PostgreSQL, evaluates biological and user-defined thresholds, and serves a
JWT-protected REST API to the Flutter mobile app.

- **Live API:** https://smart-food-box-api.onrender.com
- **Swagger UI:** https://smart-food-box-api.onrender.com/swagger
- **OpenAPI document:** https://smart-food-box-api.onrender.com/openapi/v1.json

## Architecture

```mermaid
flowchart LR
    ESP["ESP32 food box<br/>temperature · humidity · weight · lid"]
    MQTT["MQTT broker<br/>EMQX Cloud (TLS 8883)"]
    subgraph API["SmartFoodBox.Api (.NET 10, Render)"]
        WORKER["MqttTelemetryWorker"]
        TELE["TelemetryService<br/>thresholds · rules · spoilage"]
        REST["REST controllers (JWT)"]
    end
    DB[("PostgreSQL")]
    APP["Flutter mobile app"]

    ESP -- "smartbox/{deviceCode}/telemetry" --> MQTT
    MQTT -- "smartbox/+/telemetry" --> WORKER --> TELE --> DB
    APP -- "HTTPS + JWT" --> REST --> DB
```

| Layer | Technology |
|---|---|
| Hardware | ESP32 with DHT22/BME280 (temperature, humidity), HX711 load cell (weight), reed/hall sensor (lid) |
| Messaging | MQTT — EMQX Cloud in production (TLS, port 8883), Mosquitto for local development |
| Backend | ASP.NET Core (.NET 10), EF Core 10, MQTTnet 5, JWT bearer auth |
| Database | PostgreSQL (Npgsql) |
| Hosting | Docker container on Render |
| Client | Flutter mobile app |

More detail: [docs/architecture.md](docs/architecture.md) and [docs/detailed_design.md](docs/detailed_design.md).

## Repository layout

```
SmartFoodBox.Api/
├── Controllers/      REST endpoints (Auth, Boxes, Alerts, AlertRules, Analytics, FoodItems, InventoryLogs)
├── Data/             AppDbContext and seed data (food category profiles)
├── DTOs/             Request/response and MQTT payload records
├── Entities/         EF Core entities
├── Extensions/       User id and box ownership helpers
├── Migrations/       EF Core migrations (applied automatically on startup)
├── Serialization/    JSON converters for firmware payloads
├── Services/         TelemetryService, BoxProvisioning, JwtTokenService
└── Workers/          MqttTelemetryWorker (MQTT subscriber)
docker-compose.yml    Local PostgreSQL + Mosquitto
Dockerfile            Production image
```

## MQTT telemetry contract

Each box publishes JSON to:

```
smartbox/{deviceCode}/telemetry
```

```json
{
  "temperature": 4.2,
  "humidity": 82.5,
  "weight": 1250.0,
  "lidOpen": false,
  "batteryLevel": 87
}
```

| Field | Type | Unit | Notes |
|---|---|---|---|
| `temperature` | number | °C | |
| `humidity` | number | % RH | |
| `weight` | number | g | Load cell reading |
| `lidOpen` | bool | — | `true`/`false` or `1`/`0` |
| `batteryLevel` | integer | % | Optional |

- All fields are optional, but the firmware **should send all sensor fields in every message**.
  Spoilage is accumulated over the time since the previous message, so separate partial messages
  distort the exposure time.
- Telemetry for a `deviceCode` that is not registered through `POST /api/boxes` is ignored.
- Field names are case-insensitive.

## How telemetry is processed

For every message, `TelemetryService`:

1. Updates `lastSeenAt` (and `batteryLevel` if present). `GET /api/boxes` reports a box as `Online`
   while its last message is at most 2 minutes old, otherwise `Offline`
   (`TelemetrySettings:OfflineAfterSeconds`; keep it well above the firmware's send interval).
2. Stores one `SensorReading` per field with a status:

   | Sensor | Normal | Warning | Critical |
   |---|---|---|---|
   | Temperature | ≤ 4.5 °C | > 4.5 °C | > 8.0 °C |
   | Humidity | 50–92 % | < 50 % or > 92 % | — |
   | Weight | always | — | — |
   | Lid | closed, or open < 5 min | open ≥ 5 min | — |

3. Evaluates the box's **alert rules** (e.g. `Temperature > 8`, `Weight < 100`). A triggered rule
   creates an `Alert` and a `Notification`, at most once per 15 minutes while unread.
4. Raises a **lid-left-open** alert once per opening when the lid stays open for 5+ minutes.
5. Runs the **spoilage engine** for every `Fresh`/`Risk` food item in the box (see below).

Missing sensors (for example weight/lid on boxes created before they were supported) are created
automatically on the first matching reading.

### Spoilage engine

Each food item belongs to a category with storage thresholds defined by the bioengineering team:

| Category | Safe temp (°C) | Safe RH (%) | Temp alarm (°C) | RH alarm (%) | Shelf life (days) | Spoilage buffer (h) | Loss multiplier |
|---|---|---|---|---|---|---|---|
| Dairy Products | 1–4 | 80–85 | > 4.5 | > 88 | 7 | 8 | 3.0× |
| Meat, Poultry & Fish | 0–2 | 85–90 | > 4.0 | > 92 | 4 | 6 | 3.5× |
| Fresh Fruits & Vegetables | 2–6 | 85–95 | > 7.0 | < 83 or > 95 | 7 | 12 | 2.5× |
| Grains, Rice & Seeds (Dry) | 0–15 | 50–65 | > 20.0 | > 65 | 180 | 48 | 2.0× |
| Cooked Leftovers | 0–4 | 80–90 | > 5.0 | > 92 | 3 | 4 | 3.5× |

- **Outside the safe range:** extra shelf-life loss accumulates at `elapsed hours × loss multiplier`
  (doubled for dry grains above 65 % RH). Time before the item was added to the box is not counted.
- **Above an alarm trigger:** the item becomes `Risk`; after the spoilage buffer is exceeded it
  becomes `Spoiled`. Both transitions create alerts.
- **Remaining shelf life** = total shelf life − elapsed time − accumulated loss. Items with ≤ 24 h
  left become `Risk`, items with none left become `Spoiled`.

`GET /api/boxes/{deviceCode}/items` returns `freshnessStatus` (`Fresh`, `Risk`, `Spoiled` or `Consumed`)
and `estimatedRemainingDays`. Both include the accumulated loss and are evaluated at request time, so
they stay correct while the box is offline. Items with 2 days or less left are shown as `Risk`.

## REST API

All endpoints except register/login require `Authorization: Bearer <token>`. Box-scoped endpoints
only return boxes owned by the caller; another user's box returns `404`.

| Area | Method & path | Description |
|---|---|---|
| Auth | `POST /api/auth/register` | Create an account, returns a JWT |
| | `POST /api/auth/login` | Log in with email or user name, returns a JWT |
| | `GET /api/auth/me` | Current user |
| Boxes | `GET /api/boxes` | Boxes with sensors, latest readings, lid state and latest weight |
| | `POST /api/boxes` | Register a box (creates 4 sensors and default alert rules) |
| | `GET /api/boxes/{deviceCode}/readings` | Latest readings (`sensorType`, `limit`) |
| Analytics | `GET /api/boxes/{deviceCode}/analytics/readings` | Time series (`sensorType`, `hours`, `bucketMinutes`) |
| | `GET /api/boxes/{deviceCode}/analytics/summary` | Consumption/waste summary (`days`) |
| Alerts | `GET /api/boxes/{deviceCode}/alerts` | Alerts (`unreadOnly`) |
| | `PATCH /api/alerts/{id}/read` | Mark one alert as read |
| | `PATCH /api/boxes/{deviceCode}/alerts/read` | Mark all alerts of a box as read |
| Alert rules | `GET /api/boxes/{deviceCode}/alert-rules` | List rules |
| | `POST /api/boxes/{deviceCode}/alert-rules` | Create a rule (`Temperature`, `Humidity`, `Weight`, `Lid`; `>`, `<`, `>=`, `<=`) |
| | `PATCH /api/alert-rules/{id}` | Update threshold, operator or enabled state |
| | `DELETE /api/alert-rules/{id}` | Delete a rule (its alert history is kept) |
| Food items | `GET /api/categories` | Food categories |
| | `GET /api/boxes/{deviceCode}/items` | Items with freshness status |
| | `POST /api/boxes/{deviceCode}/items` | Add an item |
| | `PATCH /api/items/{id}/status` | Change item status |
| Inventory logs | `POST /api/items/{id}/consume` | Log consumption |
| | `POST /api/items/{id}/waste` | Log waste |
| | `GET /api/boxes/{deviceCode}/consumption-history` | Consumption history |
| | `GET /api/boxes/{deviceCode}/waste-logs` | Waste history |

New boxes get two default alert rules: `TEMP_HIGH` (temperature > 8 °C) and `HUMIDITY_HIGH`
(humidity > 92 %). Users can edit or delete them.

## Local development

**Requirements:** .NET 10 SDK, Docker Desktop, and optionally `dotnet-ef`
(`dotnet tool install --global dotnet-ef`).

1. Start PostgreSQL (port 5433) and Mosquitto (port 1883):

   ```bash
   docker compose up -d
   ```

2. Run the API (migrations are applied on startup):

   ```bash
   cd SmartFoodBox.Api
   dotnet run --launch-profile http
   ```

3. Open http://localhost:5020/swagger, register a user, click **Authorize** with the token and
   create a box with `POST /api/boxes`.

4. Publish test telemetry for that box:

   ```bash
   docker exec smartfoodbox-mqtt mosquitto_pub -t smartbox/box-01/telemetry \
     -m '{"temperature": 9.5, "humidity": 80, "weight": 1250, "lidOpen": true}'
   ```

   Then check `GET /api/boxes/box-01/readings` and `GET /api/boxes/box-01/alerts`.

### Database migrations

```bash
cd SmartFoodBox.Api
dotnet ef migrations add <MigrationName>
```

Pending migrations run automatically when the API starts, both locally and on Render.

## Configuration

Settings live in `SmartFoodBox.Api/appsettings.json`. The committed values are for local
development only; in production override them with environment variables (`:` becomes `__`).

| Setting | Environment variable | Description |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
| `JwtSettings:SecretKey` | `JwtSettings__SecretKey` | Signing key (keep secret, 32+ characters) |
| `JwtSettings:Issuer` | `JwtSettings__Issuer` | Token issuer |
| `JwtSettings:Audience` | `JwtSettings__Audience` | Token audience |
| `JwtSettings:ExpirationMinutes` | `JwtSettings__ExpirationMinutes` | Token lifetime (default 1440) |
| `MqttSettings:BrokerHost` | `MqttSettings__BrokerHost` | MQTT broker host |
| `MqttSettings:BrokerPort` | `MqttSettings__BrokerPort` | `1883` (plain) or `8883` (TLS) |
| `MqttSettings:Topic` | `MqttSettings__Topic` | Subscription filter, default `smartbox/+/telemetry` |
| `MqttSettings:Username` / `Password` | `MqttSettings__Username` / `MqttSettings__Password` | Broker credentials |
| `MqttSettings:UseTls` | `MqttSettings__UseTls` | `true` for EMQX Cloud |

## Deployment

The API is deployed to Render from the `main` branch using the [Dockerfile](Dockerfile); every push
to `main` triggers a new deploy. The container listens on Render's `PORT`, and forwarded headers are
enabled so HTTPS works behind Render's proxy.

On Render's free plan the service sleeps after 15 minutes without traffic. While it sleeps the MQTT
worker is not connected and telemetry is lost, so an uptime monitor requests
`/openapi/v1.json` every 5 minutes to keep it awake.

## Related repositories

- **Mobile app (Flutter):** https://github.com/sinembilgin/p11-food-box-app
