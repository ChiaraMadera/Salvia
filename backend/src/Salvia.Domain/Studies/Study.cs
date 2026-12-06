using Salvia.Domain.Common;

namespace Salvia.Domain.Studies;

public sealed class Study
{
    private readonly List<StudyFile> _files = [];

    private Study()
    {
        Title = string.Empty;
        Tags = [];
    }

    private Study(
        Guid id,
        Guid userId,
        Guid categoryId,
        Guid? appointmentId,
        DateOnly studyDate,
        string title,
        string? notes,
        string[] tags,
        DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        CategoryId = categoryId;
        AppointmentId = appointmentId;
        StudyDate = studyDate;
        Title = title;
        Notes = notes;
        Tags = tags;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public DateOnly StudyDate { get; private set; }
    public string Title { get; private set; }
    public string? Notes { get; private set; }
    public string[] Tags { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IReadOnlyCollection<StudyFile> Files => _files.AsReadOnly();

    public static Result<Study> Create(
        Guid userId,
        Guid categoryId,
        Guid? appointmentId,
        DateOnly studyDate,
        string title,
        string? notes,
        IEnumerable<string>? tags,
        DateTimeOffset createdAt)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure<Study>(DomainError.Validation("Study.InvalidUser", "User id is required."));
        }

        if (categoryId == Guid.Empty)
        {
            return Result.Failure<Study>(DomainError.Validation("Study.InvalidCategory", "Category is required."));
        }

        string trimmedTitle = (title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedTitle) || trimmedTitle.Length > 200)
        {
            return Result.Failure<Study>(DomainError.Validation(
                "Study.InvalidTitle",
                "Title must be between 1 and 200 characters."));
        }

        return Result.Success(new Study(
            Guid.NewGuid(),
            userId,
            categoryId,
            appointmentId,
            studyDate,
            trimmedTitle,
            NormalizeNotes(notes),
            NormalizeTags(tags),
            createdAt));
    }

    public Result Update(
        Guid categoryId,
        Guid? appointmentId,
        DateOnly studyDate,
        string title,
        string? notes,
        IEnumerable<string>? tags)
    {
        if (categoryId == Guid.Empty)
        {
            return Result.Failure(DomainError.Validation("Study.InvalidCategory", "Category is required."));
        }

        string trimmedTitle = (title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedTitle) || trimmedTitle.Length > 200)
        {
            return Result.Failure(DomainError.Validation(
                "Study.InvalidTitle",
                "Title must be between 1 and 200 characters."));
        }

        CategoryId = categoryId;
        AppointmentId = appointmentId;
        StudyDate = studyDate;
        Title = trimmedTitle;
        Notes = NormalizeNotes(notes);
        Tags = NormalizeTags(tags);
        return Result.Success();
    }

    private static string? NormalizeNotes(string? notes) =>
        string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

    private static string[] NormalizeTags(IEnumerable<string>? tags) =>
        (tags ?? [])
            .Select(tag => (tag ?? string.Empty).Trim().ToLowerInvariant())
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
}

public sealed class StudyFile
{
    private StudyFile()
    {
        StorageKey = string.Empty;
        FileName = string.Empty;
        ContentType = string.Empty;
    }

    private StudyFile(
        Guid id,
        Guid studyId,
        string storageKey,
        string fileName,
        string contentType,
        long sizeBytes,
        DateTimeOffset uploadedAt)
    {
        Id = id;
        StudyId = studyId;
        StorageKey = storageKey;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        UploadedAt = uploadedAt;
    }

    public Guid Id { get; private set; }
    public Guid StudyId { get; private set; }
    public string StorageKey { get; private set; }
    public string FileName { get; private set; }
    public string ContentType { get; private set; }
    public long SizeBytes { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }

    public static Result<StudyFile> Create(
        Guid studyId,
        string storageKey,
        FileMetadata metadata,
        DateTimeOffset uploadedAt)
    {
        if (studyId == Guid.Empty)
        {
            return Result.Failure<StudyFile>(DomainError.Validation("StudyFile.InvalidStudy", "Study id is required."));
        }

        if (string.IsNullOrWhiteSpace(storageKey))
        {
            return Result.Failure<StudyFile>(DomainError.Validation("StudyFile.InvalidKey", "Storage key is required."));
        }

        return Result.Success(new StudyFile(
            Guid.NewGuid(),
            studyId,
            storageKey.Trim(),
            metadata.FileName,
            metadata.ContentType,
            metadata.SizeBytes,
            uploadedAt));
    }
}
