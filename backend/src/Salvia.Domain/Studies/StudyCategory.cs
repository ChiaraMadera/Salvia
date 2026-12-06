using System.Globalization;
using System.Text;
using Salvia.Domain.Common;

namespace Salvia.Domain.Studies;

public sealed class StudyCategory
{
    private StudyCategory()
    {
        Name = string.Empty;
        Slug = string.Empty;
    }

    private StudyCategory(Guid id, Guid userId, string name, string slug)
    {
        Id = id;
        UserId = userId;
        Name = name;
        Slug = slug;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public string Slug { get; private set; }

    public static Result<StudyCategory> Create(Guid userId, string name, string? explicitSlug = null)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure<StudyCategory>(DomainError.Validation(
                "StudyCategory.InvalidUser",
                "User id is required."));
        }

        string trimmedName = (name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedName) || trimmedName.Length > 100)
        {
            return Result.Failure<StudyCategory>(DomainError.Validation(
                "StudyCategory.InvalidName",
                "Category name must be between 1 and 100 characters."));
        }

        string slug = GenerateSlug(string.IsNullOrWhiteSpace(explicitSlug) ? trimmedName : explicitSlug);
        if (string.IsNullOrWhiteSpace(slug))
        {
            return Result.Failure<StudyCategory>(DomainError.Validation(
                "StudyCategory.InvalidName",
                "Category name must contain alphanumeric characters."));
        }

        return Result.Success(new StudyCategory(Guid.NewGuid(), userId, trimmedName, slug));
    }

    public static string GenerateSlug(string input)
    {
        string normalized = input.Trim().Normalize(NormalizationForm.FormD);
        StringBuilder builder = new(normalized.Length);
        bool lastWasDash = false;

        foreach (char c in normalized)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            char lower = char.ToLowerInvariant(c);
            if (char.IsAsciiLetterOrDigit(lower))
            {
                builder.Append(lower);
                lastWasDash = false;
            }
            else if (!lastWasDash && builder.Length > 0)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        return builder.ToString().Trim('-');
    }
}
