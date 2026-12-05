using FluentAssertions;
using FluentValidation.Results;
using Salvia.Application.Features.Auth;

namespace Salvia.Application.UnitTests.Features.Auth;

public sealed class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Fact]
    public void Validate_WithValidCredentials_Succeeds()
    {
        ValidationResult result = _validator.Validate(new LoginCommand("owner@salvia.local", "Secret123!"));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "Secret123!")]
    [InlineData("invalid-email", "Secret123!")]
    [InlineData("owner@salvia.local", "")]
    public void Validate_WithMissingOrInvalidFields_Fails(string email, string password)
    {
        ValidationResult result = _validator.Validate(new LoginCommand(email, password));

        result.IsValid.Should().BeFalse();
    }
}
