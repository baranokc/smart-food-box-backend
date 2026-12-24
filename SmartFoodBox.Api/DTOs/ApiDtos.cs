using System.Text.Json.Serialization;
using SmartFoodBox.Api.Serialization;

namespace SmartFoodBox.Api.DTOs;

/// <summary>
/// MQTT payload published by the box firmware on smartbox/{deviceCode}/telemetry.
/// Example: {"temperature": 4.2, "humidity": 82.5, "weight": 1250.0, "lidOpen": false, "batteryLevel": 87}
/// </summary>
public record TelemetryPayloadDto(
    double? Temperature,
    double? Humidity,
    double? Weight, // grams
    [property: JsonConverter(typeof(FlexibleNullableBoolConverter))] bool? LidOpen, // true/false or 1/0
    int? BatteryLevel
);

public record CreateFoodItemDto(
    Guid CategoryId,
    string Name,
    double Quantity,
    string QuantityUnit,
    DateTime ExpectedExpirationAt,
    string? Notes
);

public record UpdateFoodItemStatusDto(
    string Status // "Fresh", "Risk", "Consumed", "Spoiled" ("Expired" is stored as "Spoiled")
);