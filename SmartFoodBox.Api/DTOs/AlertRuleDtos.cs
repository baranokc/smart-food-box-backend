namespace SmartFoodBox.Api.DTOs;

public record CreateAlertRuleDto(
    string SensorType,          // "Temperature", "Humidity", "Weight"
    string RuleType,            // "TEMP_HIGH", "HUMIDITY_HIGH", vb.
    double ThresholdValue,
    string ComparisonOperator   // ">", "<", ">=", "<="
);

public record UpdateAlertRuleDto(
    double? ThresholdValue,
    string? ComparisonOperator,
    bool? IsEnabled
);