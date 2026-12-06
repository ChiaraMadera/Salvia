using FluentValidation;
using Salvia.Domain.Common;

namespace Salvia.Application.Features.Studies;

public sealed record CreateStudyCategoryCommand(string Name);

public sealed record StudyCategoryResponse(Guid Id, string Name, string Slug);

public sealed record CreateStudyCommand(
    Guid CategoryId,
    Guid? AppointmentId,
    DateOnly StudyDate,
    string Title,
    string? Notes,
    IReadOnlyList<string>? Tags);

public sealed record UpdateStudyCommand(
    Guid CategoryId,
    Guid? AppointmentId,
    DateOnly StudyDate,
    string Title,
    string? Notes,
    IReadOnlyList<string>? Tags);

public sealed record RequestUploadUrlCommand(
    string FileName,
    string ContentType,
    long SizeBytes);

public sealed record UploadUrlResponse(
    string UploadUrl,
    string StorageKey,
    int ExpiresInSeconds);

public sealed record ConfirmStudyFileCommand(
    string StorageKey,
    string FileName,
    string ContentType,
    long SizeBytes);

public sealed record DownloadUrlResponse(
    string DownloadUrl,
    int ExpiresInSeconds);

public sealed record StudyFileResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAt);

public sealed record StudySummaryResponse(
    Guid Id,
    Guid CategoryId,
    Guid? AppointmentId,
    DateOnly StudyDate,
    string Title,
    string? Notes,
    IReadOnlyList<string> Tags,
    int FileCount,
    DateTimeOffset CreatedAt);

public sealed record StudyDetailResponse(
    Guid Id,
    Guid CategoryId,
    Guid? AppointmentId,
    DateOnly StudyDate,
    string Title,
    string? Notes,
    IReadOnlyList<string> Tags,
    IReadOnlyList<StudyFileResponse> Files,
    DateTimeOffset CreatedAt);

public static class StudyErrors
{
    public static readonly DomainError CategoryNotFound = DomainError.NotFound(
        "StudyCategory.NotFound",
        "Study category was not found.");

    public static readonly DomainError CategoryAlreadyExists = DomainError.Conflict(
        "StudyCategory.AlreadyExists",
        "A study category with that name already exists.");

    public static readonly DomainError StudyNotFound = DomainError.NotFound(
        "Study.NotFound",
        "Study was not found.");

    public static readonly DomainError FileNotFound = DomainError.NotFound(
        "StudyFile.NotFound",
        "Study file was not found.");

    public static readonly DomainError InvalidStorageKey = DomainError.Validation(
        "StudyFile.InvalidStorageKey",
        "Storage key does not belong to this study.");
}

public sealed class CreateStudyCategoryCommandValidator : AbstractValidator<CreateStudyCategoryCommand>
{
    public CreateStudyCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public sealed class CreateStudyCommandValidator : AbstractValidator<CreateStudyCommand>
{
    public CreateStudyCommandValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}

public sealed class UpdateStudyCommandValidator : AbstractValidator<UpdateStudyCommand>
{
    public UpdateStudyCommandValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
