namespace SmartFoodBox.Api.DTOs;

public record LogConsumptionDto(
    double ConsumedQuantity
);

public record LogWasteDto(
    double WastedQuantity,
    string Reason // "Expired", "TemperatureBreach", "Other"
);