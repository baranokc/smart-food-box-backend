using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.Entities;

namespace SmartFoodBox.Api.Services;

public static class SensorTypes
{
    public const string Temperature = "Temperature";
    public const string Humidity = "Humidity";
    public const string Weight = "Weight";
    public const string Lid = "Lid";

    private static readonly Dictionary<string, (string Unit, string SerialPrefix)> Definitions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [Temperature] = ("°C", "TMP"),
            [Humidity] = ("%", "HUM"),
            [Weight] = ("g", "WGT"),
            [Lid] = ("open", "LID") // 1 = open, 0 = closed
        };

    public static IReadOnlyCollection<string> All => Definitions.Keys;

    public static bool IsKnown(string sensorType) => Definitions.ContainsKey(sensorType);

    public static string UnitOf(string sensorType) => Definitions[sensorType].Unit;

    public static string SerialPrefixOf(string sensorType) => Definitions[sensorType].SerialPrefix;
}

public static class BoxProvisioning
{
    // Default custom rules for every new box. Values mirror the sensor-level "Critical"
    // temperature and "Warning" humidity thresholds in TelemetryService; users can edit them.
    public const double DefaultTempHighThreshold = 8.0;
    public const double DefaultHumidityHighThreshold = 92.0;

    /// <summary>
    /// Returns the box's sensor of the given type, creating and tracking it if missing.
    /// Requires <see cref="FoodBox.Sensors"/> to be loaded.
    /// </summary>
    public static Sensor GetOrAddSensor(AppDbContext db, FoodBox box, string sensorType, DateTime now)
    {
        var sensor = box.Sensors.FirstOrDefault(s =>
            s.SensorType.Equals(sensorType, StringComparison.OrdinalIgnoreCase));

        if (sensor is not null) return sensor;

        sensor = new Sensor
        {
            Id = Guid.NewGuid(),
            BoxId = box.Id,
            SensorType = sensorType,
            SerialNumber = $"{SensorTypes.SerialPrefixOf(sensorType)}-{box.DeviceCode}",
            Unit = SensorTypes.UnitOf(sensorType),
            CreatedAt = now
        };

        db.Sensors.Add(sensor);
        box.Sensors.Add(sensor);
        return sensor;
    }

    /// <summary>
    /// Adds every standard sensor (temperature, humidity, weight, lid) and the default
    /// alert rules to a newly created box.
    /// </summary>
    public static void ProvisionNewBox(AppDbContext db, FoodBox box, DateTime now)
    {
        foreach (var type in SensorTypes.All)
        {
            GetOrAddSensor(db, box, type, now);
        }

        db.AlertRules.AddRange(
            CreateRule(box, GetOrAddSensor(db, box, SensorTypes.Temperature, now), "TEMP_HIGH", DefaultTempHighThreshold, now),
            CreateRule(box, GetOrAddSensor(db, box, SensorTypes.Humidity, now), "HUMIDITY_HIGH", DefaultHumidityHighThreshold, now));
    }

    private static AlertRule CreateRule(FoodBox box, Sensor sensor, string ruleType, double threshold, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        BoxId = box.Id,
        SensorId = sensor.Id,
        RuleType = ruleType,
        ThresholdValue = threshold,
        ComparisonOperator = ">",
        IsEnabled = true,
        CreatedAt = now
    };
}
