namespace SmartFoodBox.Api.DTOs;

public record CreateAlertRuleDto(
    string SensorType,          // "Temperature", "Humidity", "Weight", "Lid"
    string RuleType,            // "TEMP_HIGH", "HUMIDITY_HIGH", "WEIGHT_LOW", etc.
    double ThresholdValue,
    string ComparisonOperator   // ">", "<", ">=", "<="
);

public record UpdateAlertRuleDto(
    double? ThresholdValue,
    string? ComparisonOperator,
    bool? IsEnabled
);