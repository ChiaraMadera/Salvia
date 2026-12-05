using Salvia.Domain.Common;

namespace Salvia.Application.Features.Auth;

public sealed record LoginCommand(string Email, string Password);

public sealed record AuthTokensResult(string AccessToken, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);

public sealed record CurrentUserResponse(Guid Id, string Email);

public static class AuthErrors
{
    public static readonly DomainError InvalidCredentials = DomainError.Unauthorized(
        "Auth.InvalidCredentials",
        "Invalid email or password.");

    public static readonly DomainError InvalidRefreshToken = DomainError.Unauthorized(
        "Auth.InvalidRefreshToken",
        "Refresh token is invalid, expired, or revoked.");

    public static readonly DomainError UserNotFound = DomainError.Unauthorized(
        "Auth.UserNotFound",
        "Authenticated user was not found.");
}
