using FluentAssertions;
using Salvia.Domain.Auth;
using Salvia.Domain.Common;

namespace Salvia.Domain.UnitTests.Auth;

public sealed class RefreshTokenTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithFutureExpiration_ReturnsActiveRefreshToken()
    {
        Guid userId = Guid.NewGuid();
        DateTimeOffset expiresAt = FixedNow.AddDays(30);

        Result<RefreshToken> result = RefreshToken.Create(userId, "sha256-token-hash", expiresAt, FixedNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.UserId.Should().Be(userId);
        result.Value.TokenHash.Should().Be("sha256-token-hash");
        result.Value.ExpiresAt.Should().Be(expiresAt);
        result.Value.RevokedAt.Should().BeNull();
        result.Value.IsActive(FixedNow).Should().BeTrue();
    }

    [Fact]
    public void Create_WithNonFutureExpiration_ReturnsValidationFailure()
    {
        Result<RefreshToken> result = RefreshToken.Create(Guid.NewGuid(), "sha256-token-hash", FixedNow, FixedNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("RefreshToken.InvalidExpiration");
    }

    [Fact]
    public void IsActive_WhenExpired_ReturnsFalse()
    {
        Result<RefreshToken> created = RefreshToken.Create(Guid.NewGuid(), "sha256-token-hash", FixedNow.AddMinutes(10), FixedNow);

        created.Value.IsActive(FixedNow.AddMinutes(10)).Should().BeFalse();
        created.Value.IsActive(FixedNow.AddMinutes(11)).Should().BeFalse();
    }

    [Fact]
    public void Revoke_MarksTokenInactiveAndIsIdempotent()
    {
        Result<RefreshToken> created = RefreshToken.Create(Guid.NewGuid(), "sha256-token-hash", FixedNow.AddDays(7), FixedNow);
        DateTimeOffset firstRevoke = FixedNow.AddHours(1);
        DateTimeOffset secondRevoke = FixedNow.AddHours(2);

        created.Value.Revoke(firstRevoke);
        created.Value.Revoke(secondRevoke);

        created.Value.RevokedAt.Should().Be(firstRevoke);
        created.Value.IsActive(firstRevoke).Should().BeFalse();
    }
}
