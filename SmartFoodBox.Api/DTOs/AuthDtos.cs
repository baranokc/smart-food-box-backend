namespace SmartFoodBox.Api.DTOs;

public record RegisterDto(
    string FullName,
    string UserName,
    string Email,
    string Password
);

public record LoginDto(
    string EmailOrUserName,
    string Password
);

public record AuthResponseDto(
    string Token,
    DateTime ExpiresAt,
    Guid UserId,
    string FullName,
    string UserName,
    string Email
);