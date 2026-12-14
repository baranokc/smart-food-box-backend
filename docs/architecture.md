## 1. High-Level System Architecture (Production)

```mermaid
flowchart LR
    subgraph IoT["IoT Hardware Layer"]
        BOX["Smart Food Box (ESP32)<br/>Temperature & humidity (DHT22 / BME280)<br/>Weight (HX711 load cell)<br/>Lid state (reed / hall sensor)"]
    end

    subgraph Broker["Messaging Layer"]
        MQTT["EMQX Cloud<br/>MQTT broker (TLS, port 8883)"]
    end

    subgraph Render["Application Layer (Render, Docker)"]
        WORKER["MqttTelemetryWorker<br/>(BackgroundService)"]
        SERVICE["TelemetryService<br/>thresholds · alert rules · lid · spoilage"]
        API["REST API controllers<br/>(JWT bearer auth)"]
    end

    subgraph Storage["Persistence Layer"]
        DB[("Render PostgreSQL")]
    end

    subgraph Clients["Client Layer"]
        MOBILE["Flutter mobile app"]
    end

    MONITOR["Uptime monitor<br/>(keep-alive, every 5 min)"]

    BOX -- "Publish JSON over TLS<br/>smartbox/{deviceCode}/telemetry" --> MQTT
    MQTT -- "Subscribe<br/>smartbox/+/telemetry" --> WORKER
    WORKER --> SERVICE
    SERVICE -- "EF Core read / write" --> DB
    MOBILE -- "HTTPS + JWT" --> API
    API -- "EF Core read / write" --> DB
    MONITOR -- "GET /openapi/v1.json" --> API
```

| Component | Role |
|---|---|
| ESP32 food box | Reads the sensors and publishes `temperature`, `humidity`, `weight` and `lidOpen` as one JSON message per interval. |
| EMQX Cloud | Managed MQTT broker. Devices and the API connect over TLS (port 8883) with username/password authentication. |
| `MqttTelemetryWorker` | Hosted service inside the API. Connects to the broker, subscribes to `smartbox/+/telemetry`, reconnects every 5 seconds if the connection drops, and hands each message to `TelemetryService`. |
| `TelemetryService` | Stores sensor readings, evaluates alert rules and the lid-open timer, runs the spoilage engine and creates alerts and notifications. |
| REST API controllers | JWT-protected endpoints used by the mobile app: auth, boxes, readings, analytics, alerts, alert rules, food items and inventory logs. Box-scoped data is only returned to the box owner. |
| Render PostgreSQL | Stores users, boxes, sensors, readings, food items, alert rules, alerts, notifications and consumption/waste logs. |
| Flutter mobile app | Client for registration/login, live sensor values, charts, food inventory and alert management. |
| Uptime monitor | Requests the API every 5 minutes so the free Render instance does not sleep. While it sleeps the MQTT worker is disconnected and telemetry is lost. |

## 2. Telemetry Processing Flow

```mermaid
sequenceDiagram
    autonumber
    participant ESP as ESP32 box
    participant EMQX as EMQX Cloud
    participant W as MqttTelemetryWorker
    participant T as TelemetryService
    participant DB as PostgreSQL

    ESP->>EMQX: PUBLISH smartbox/box-01/telemetry<br/>{"temperature", "humidity", "weight", "lidOpen"}
    EMQX->>W: Deliver message (subscription smartbox/+/telemetry)
    W->>W: Read deviceCode from topic, deserialize payload
    W->>T: ProcessTelemetryAsync(deviceCode, payload)
    T->>DB: Load active box with sensors, enabled rules and Fresh/Risk items
    alt Box not registered
        T-->>W: Ignore message
    else Box found
        T->>T: Mark box Online, update lastSeenAt
        T->>T: Add one SensorReading per field (Normal / Warning / Critical)
        T->>T: Evaluate alert rules (e.g. TEMP_HIGH, WEIGHT_LOW)
        T->>T: Update lid state, alert if open for 5+ minutes
        T->>T: Spoilage engine: accumulate shelf-life loss, Fresh → Risk → Spoiled
        T->>DB: SaveChanges (readings, box state, items, alerts, notifications)
    end
```

## 3. Mobile Request Flow

```mermaid
sequenceDiagram
    autonumber
    participant App as Flutter app
    participant API as REST API
    participant DB as PostgreSQL

    App->>API: POST /api/auth/login
    API->>DB: Verify user and password hash
    API-->>App: JWT (default lifetime 24 h)
    App->>API: GET /api/boxes/{deviceCode}/alerts<br/>Authorization: Bearer token
    API->>API: Validate JWT, read user id
    API->>DB: Does this user own the box?
    alt Box owned by the user
        API->>DB: Query alerts
        API-->>App: 200 OK + alerts
    else Not owned or not found
        API-->>App: 404 Not Found
    end
```

Requests without a valid token are rejected with `401 Unauthorized`.

## 4. Deployment Pipeline

```mermaid
flowchart LR
    DEV["Developer"] -- "git push main" --> GH["GitHub<br/>smart-food-box-backend"]
    GH -- "Auto deploy" --> BUILD["Render build<br/>(Dockerfile, .NET 10 SDK)"]
    BUILD --> RUN["Container start<br/>ASP.NET Core runtime"]
    RUN -- "Apply pending EF Core migrations" --> DB[("Render PostgreSQL")]
    RUN -- "Connect over TLS" --> MQTT["EMQX Cloud"]
```

- Production settings (database connection string, MQTT broker host and credentials, JWT
  settings) are set as Render environment variables, which override `appsettings.json`.
- Render terminates HTTPS at its proxy; the API reads `X-Forwarded-For` / `X-Forwarded-Proto`
  so generated URLs use `https`.
- Swagger UI is served at `/swagger` and the OpenAPI document at `/openapi/v1.json`.

## 5. Local Development Environment

```mermaid
flowchart LR
    PUB["mosquitto_pub<br/>(test messages)"] -- "smartbox/{deviceCode}/telemetry" --> MOSQ["Eclipse Mosquitto<br/>Docker, port 1883"]
    MOSQ --> API["SmartFoodBox.Api<br/>dotnet run, http://localhost:5020"]
    API --> PG[("PostgreSQL 16<br/>Docker, port 5433")]
    SWAGGER["Swagger UI<br/>localhost:5020/swagger"] --> API
```

`docker compose up -d` starts PostgreSQL and Mosquitto; the API uses the local settings in
`appsettings.json` (plain MQTT on port 1883, no TLS).
