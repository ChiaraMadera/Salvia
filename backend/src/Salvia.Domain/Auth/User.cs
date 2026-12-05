using System.Net.Mail;
using Salvia.Domain.Common;

namespace Salvia.Domain.Auth;

public sealed class User
{
    private User()
    {
        Email = string.Empty;
        PasswordHash = string.Empty;
    }

    private User(Guid id, string email, string passwordHash, DateTimeOffset createdAt)
    {
        Id = id;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<User> Create(string email, string passwordHash, DateTimeOffset createdAt)
    {
        string normalizedEmail = NormalizeEmail(email);
        if (!IsValidEmail(normalizedEmail))
        {
            return Result.Failure<User>(DomainError.Validation(
                "User.InvalidEmail",
                "A valid email address is required."));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return Result.Failure<User>(DomainError.Validation(
                "User.InvalidPasswordHash",
                "Password hash is required."));
        }

        return Result.Success(new User(Guid.NewGuid(), normalizedEmail, passwordHash, createdAt));
    }

    public static string NormalizeEmail(string email) =>
        (email ?? string.Empty).Trim().ToLowerInvariant();

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return false;
        }

        return MailAddress.TryCreate(email, out MailAddress? parsed)
            && string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase);
    }
}
