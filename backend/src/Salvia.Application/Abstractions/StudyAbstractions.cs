using Salvia.Domain.Studies;

namespace Salvia.Application.Abstractions;

public interface IStudyCategoryRepository
{
    Task<IReadOnlyList<StudyCategory>> ListByUserIdAsync(Guid userId, CancellationToken ct);
    Task<StudyCategory?> GetByIdAsync(Guid userId, Guid categoryId, CancellationToken ct);
    Task<StudyCategory?> GetBySlugAsync(Guid userId, string slug, CancellationToken ct);
    Task AddAsync(StudyCategory category, CancellationToken ct);
}

public sealed record StudyListFilter(
    Guid? CategoryId,
    string? Search,
    DateOnly? From,
    DateOnly? To);

public interface IStudyRepository
{
    Task<IReadOnlyList<Study>> ListAsync(Guid userId, StudyListFilter filter, CancellationToken ct);
    Task<Study?> GetByIdWithFilesAsync(Guid userId, Guid studyId, CancellationToken ct);
    Task AddAsync(Study study, CancellationToken ct);
    Task AddFileAsync(StudyFile file, CancellationToken ct);
    void Remove(Study study);
    void RemoveFile(StudyFile file);
}

public sealed record PresignedUrlResult(string Url, int ExpiresInSeconds);

public interface IFileStorageService
{
    Task<PresignedUrlResult> CreateUploadUrlAsync(
        string storageKey,
        string contentType,
        long sizeBytes,
        CancellationToken ct);

    Task<PresignedUrlResult> CreateDownloadUrlAsync(
        string storageKey,
        string fileName,
        string contentType,
        CancellationToken ct);

    Task DeleteObjectAsync(string storageKey, CancellationToken ct);
}
