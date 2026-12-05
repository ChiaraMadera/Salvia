using Salvia.Domain.Common;

namespace Salvia.Domain.Auth;

public sealed class RefreshToken
{
    private RefreshToken()
    {
        TokenHash = string.Empty;
    }

    private RefreshToken(Guid id, Guid userId, string tokenHash, DateTimeOffset expiresAt)
    {
        Id = id;
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public static Result<RefreshToken> Create(
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset now)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure<RefreshToken>(DomainError.Validation(
                "RefreshToken.InvalidUser",
                "User id is required."));
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            return Result.Failure<RefreshToken>(DomainError.Validation(
                "RefreshToken.InvalidHash",
                "Token hash is required."));
        }

        if (expiresAt <= now)
        {
            return Result.Failure<RefreshToken>(DomainError.Validation(
                "RefreshToken.InvalidExpiration",
                "Refresh token expiration must be in the future."));
        }

        return Result.Success(new RefreshToken(Guid.NewGuid(), userId, tokenHash, expiresAt));
    }

    public bool IsActive(DateTimeOffset now) =>
        RevokedAt is null && ExpiresAt > now;

    public void Revoke(DateTimeOffset revokedAt)
    {
        RevokedAt ??= revokedAt;
    }
}
