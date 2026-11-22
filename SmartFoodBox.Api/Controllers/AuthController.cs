using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.DTOs;
using SmartFoodBox.Api.Entities;
using SmartFoodBox.Api.Services;

namespace SmartFoodBox.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtTokenService _jwtService;

    public AuthController(
        AppDbContext db,
        IPasswordHasher<User> passwordHasher,
        JwtTokenService jwtService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) ||
            string.IsNullOrWhiteSpace(dto.UserName) ||
            string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest(new { error = "Email, UserName, and Password are required." });
        }

        if (dto.Password.Length < 6)
            return BadRequest(new { error = "Password must be at least 6 characters long." });

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var normalizedUserName = dto.UserName.Trim();

        bool exists = await _db.Users.AnyAsync(
            u => u.Email.ToLower() == normalizedEmail || u.UserName.ToLower() == normalizedUserName.ToLower(),
            ct);

        if (exists)
            return Conflict(new { error = "A user with this email or username already exists." });

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = string.IsNullOrWhiteSpace(dto.FullName) ? normalizedUserName : dto.FullName.Trim(),
            UserName = normalizedUserName,
            Email = normalizedEmail,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        var (token, expiresAt) = _jwtService.GenerateToken(user);

        return Ok(new AuthResponseDto(token, expiresAt, user.Id, user.FullName, user.UserName, user.Email));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.EmailOrUserName) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest(new { error = "Credentials are required." });

        var identifier = dto.EmailOrUserName.Trim().ToLowerInvariant();

        var user = await _db.Users.FirstOrDefaultAsync(
            u => u.Email.ToLower() == identifier || u.UserName.ToLower() == identifier,
            ct);

        if (user is null)
            return Unauthorized(new { error = "Invalid credentials." });

        // Support initial seed user ("demo_hash" -> "demo123") and upgrade hash on first login
        if (user.PasswordHash == "demo_hash")
        {
            if (dto.Password != "demo123")
                return Unauthorized(new { error = "Invalid credentials." });

            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
            if (result == PasswordVerificationResult.Failed)
                return Unauthorized(new { error = "Invalid credentials." });
        }

        var (token, expiresAt) = _jwtService.GenerateToken(user);

        return Ok(new AuthResponseDto(token, expiresAt, user.Id, user.FullName, user.UserName, user.Email));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!Guid.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.UserName,
                u.Email,
                u.CreatedAt
            })
            .FirstOrDefaultAsync(ct);

        return user is null ? NotFound() : Ok(user);
    }
}