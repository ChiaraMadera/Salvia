using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Salvia.Application.Abstractions;
using Salvia.Domain.Auth;

namespace Salvia.Infrastructure.Security;

public sealed class JwtTokenService : ITokenService
{
    private const int DefaultAccessTokenMinutes = 15;
    private const int DefaultRefreshTokenDays = 30;
    private const int RefreshTokenBytes = 64;

    private readonly IConfiguration _configuration;
    private readonly IClock _clock;

    public JwtTokenService(IConfiguration configuration, IClock clock)
    {
        _configuration = configuration;
        _clock = clock;
    }

    public TimeSpan RefreshTokenLifetime
    {
        get
        {
            int days = int.TryParse(_configuration["Jwt:RefreshTokenDays"], out int parsed) && parsed > 0
                ? parsed
                : DefaultRefreshTokenDays;
            return TimeSpan.FromDays(days);
        }
    }

    public string GenerateAccessToken(User user)
    {
        string? secret = _configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
        {
            throw new InvalidOperationException("Jwt:Secret must be configured and at least 32 bytes long.");
        }
        string issuer = _configuration["Jwt:Issuer"] ?? "salvia-api";
        string audience = _configuration["Jwt:Audience"] ?? "salvia-client";
        int accessMinutes = int.TryParse(_configuration["Jwt:AccessTokenMinutes"], out int parsedMinutes)
            && parsedMinutes > 0
            && parsedMinutes <= 15
            ? parsedMinutes
            : DefaultAccessTokenMinutes;

        DateTime now = _clock.UtcNow.UtcDateTime;
        SymmetricSecurityKey signingKey = new(Encoding.UTF8.GetBytes(secret));
        SigningCredentials credentials = new(signingKey, SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        ];

        JwtSecurityToken token = new(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now,
            expires: now.AddMinutes(accessMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(RefreshTokenBytes);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string HashRefreshToken(string rawToken)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexStringLower(hash);
    }
}
