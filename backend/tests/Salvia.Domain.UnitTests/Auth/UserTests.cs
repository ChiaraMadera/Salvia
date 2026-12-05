using FluentAssertions;
using Salvia.Domain.Auth;
using Salvia.Domain.Common;

namespace Salvia.Domain.UnitTests.Auth;

public sealed class UserTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidInput_NormalizesEmailAndReturnsUser()
    {
        Result<User> result = User.Create("  Owner@Salvia.Local  ", "argon2id$hash", FixedNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBe(Guid.Empty);
        result.Value.Email.Should().Be("owner@salvia.local");
        result.Value.PasswordHash.Should().Be("argon2id$hash");
        result.Value.CreatedAt.Should().Be(FixedNow);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public void Create_WithInvalidEmail_ReturnsValidationFailure(string invalidEmail)
    {
        Result<User> result = User.Create(invalidEmail, "argon2id$hash", FixedNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.InvalidEmail");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyPasswordHash_ReturnsValidationFailure(string invalidHash)
    {
        Result<User> result = User.Create("owner@salvia.local", invalidHash, FixedNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.InvalidPasswordHash");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }
}
