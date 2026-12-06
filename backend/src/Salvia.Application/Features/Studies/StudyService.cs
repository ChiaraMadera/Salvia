using Salvia.Application.Abstractions;
using Salvia.Domain.Common;
using Salvia.Domain.Studies;

namespace Salvia.Application.Features.Studies;

public interface IStudyService
{
    Task<IReadOnlyList<StudySummaryResponse>> ListAsync(Guid userId, StudyListFilter filter, CancellationToken ct);
    Task<Result<StudyDetailResponse>> GetByIdAsync(Guid userId, Guid studyId, CancellationToken ct);
    Task<Result<StudyDetailResponse>> CreateAsync(Guid userId, CreateStudyCommand command, CancellationToken ct);
    Task<Result<StudyDetailResponse>> UpdateAsync(Guid userId, Guid studyId, UpdateStudyCommand command, CancellationToken ct);
    Task<Result> DeleteAsync(Guid userId, Guid studyId, CancellationToken ct);
    Task<Result<UploadUrlResponse>> RequestUploadUrlAsync(Guid userId, Guid studyId, RequestUploadUrlCommand command, CancellationToken ct);
    Task<Result<StudyFileResponse>> ConfirmFileUploadAsync(Guid userId, Guid studyId, ConfirmStudyFileCommand command, CancellationToken ct);
    Task<Result<DownloadUrlResponse>> GetDownloadUrlAsync(Guid userId, Guid studyId, Guid fileId, CancellationToken ct);
    Task<Result> DeleteFileAsync(Guid userId, Guid studyId, Guid fileId, CancellationToken ct);
}

public sealed class StudyService : IStudyService
{
    private readonly IStudyRepository _studyRepository;
    private readonly IStudyCategoryRepository _categoryRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public StudyService(
        IStudyRepository studyRepository,
        IStudyCategoryRepository categoryRepository,
        IFileStorageService fileStorageService,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _studyRepository = studyRepository;
        _categoryRepository = categoryRepository;
        _fileStorageService = fileStorageService;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<IReadOnlyList<StudySummaryResponse>> ListAsync(
        Guid userId,
        StudyListFilter filter,
        CancellationToken ct)
    {
        IReadOnlyList<Study> studies = await _studyRepository.ListAsync(userId, filter, ct);
        return studies
            .Select(study => new StudySummaryResponse(
                study.Id,
                study.CategoryId,
                study.AppointmentId,
                study.StudyDate,
                study.Title,
                study.Notes,
                study.Tags,
                study.Files.Count,
                study.CreatedAt))
            .ToArray();
    }

    public async Task<Result<StudyDetailResponse>> GetByIdAsync(Guid userId, Guid studyId, CancellationToken ct)
    {
        Study? study = await _studyRepository.GetByIdWithFilesAsync(userId, studyId, ct);
        if (study is null)
        {
            return Result.Failure<StudyDetailResponse>(StudyErrors.StudyNotFound);
        }

        return Result.Success(ToDetail(study));
    }

    public async Task<Result<StudyDetailResponse>> CreateAsync(
        Guid userId,
        CreateStudyCommand command,
        CancellationToken ct)
    {
        StudyCategory? category = await _categoryRepository.GetByIdAsync(userId, command.CategoryId, ct);
        if (category is null)
        {
            return Result.Failure<StudyDetailResponse>(StudyErrors.CategoryNotFound);
        }

        Result<Study> created = Study.Create(
            userId,
            command.CategoryId,
            command.AppointmentId,
            command.StudyDate,
            command.Title,
            command.Notes,
            command.Tags,
            _clock.UtcNow);

        if (created.IsFailure)
        {
            return Result.Failure<StudyDetailResponse>(created.Error);
        }

        await _studyRepository.AddAsync(created.Value, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success(ToDetail(created.Value));
    }

    public async Task<Result<StudyDetailResponse>> UpdateAsync(
        Guid userId,
        Guid studyId,
        UpdateStudyCommand command,
        CancellationToken ct)
    {
        Study? study = await _studyRepository.GetByIdWithFilesAsync(userId, studyId, ct);
        if (study is null)
        {
            return Result.Failure<StudyDetailResponse>(StudyErrors.StudyNotFound);
        }

        StudyCategory? category = await _categoryRepository.GetByIdAsync(userId, command.CategoryId, ct);
        if (category is null)
        {
            return Result.Failure<StudyDetailResponse>(StudyErrors.CategoryNotFound);
        }

        Result updated = study.Update(
            command.CategoryId,
            command.AppointmentId,
            command.StudyDate,
            command.Title,
            command.Notes,
            command.Tags);

        if (updated.IsFailure)
        {
            return Result.Failure<StudyDetailResponse>(updated.Error);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return Result.Success(ToDetail(study));
    }

    public async Task<Result> DeleteAsync(Guid userId, Guid studyId, CancellationToken ct)
    {
        Study? study = await _studyRepository.GetByIdWithFilesAsync(userId, studyId, ct);
        if (study is null)
        {
            return Result.Failure(StudyErrors.StudyNotFound);
        }

        foreach (StudyFile file in study.Files)
        {
            await _fileStorageService.DeleteObjectAsync(file.StorageKey, ct);
        }

        _studyRepository.Remove(study);
        await _unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<UploadUrlResponse>> RequestUploadUrlAsync(
        Guid userId,
        Guid studyId,
        RequestUploadUrlCommand command,
        CancellationToken ct)
    {
        Study? study = await _studyRepository.GetByIdWithFilesAsync(userId, studyId, ct);
        if (study is null)
        {
            return Result.Failure<UploadUrlResponse>(StudyErrors.StudyNotFound);
        }

        Result<FileMetadata> metadata = FileMetadata.Create(command.FileName, command.ContentType, command.SizeBytes);
        if (metadata.IsFailure)
        {
            return Result.Failure<UploadUrlResponse>(metadata.Error);
        }

        string extension = Path.GetExtension(metadata.Value.FileName).ToLowerInvariant();
        string storageKey = $"{BuildStudyKeyPrefix(userId, studyId)}{Guid.NewGuid():N}{extension}";

        PresignedUrlResult presigned = await _fileStorageService.CreateUploadUrlAsync(
            storageKey,
            metadata.Value.ContentType,
            metadata.Value.SizeBytes,
            ct);

        return Result.Success(new UploadUrlResponse(presigned.Url, storageKey, presigned.ExpiresInSeconds));
    }

    public async Task<Result<StudyFileResponse>> ConfirmFileUploadAsync(
        Guid userId,
        Guid studyId,
        ConfirmStudyFileCommand command,
        CancellationToken ct)
    {
        Study? study = await _studyRepository.GetByIdWithFilesAsync(userId, studyId, ct);
        if (study is null)
        {
            return Result.Failure<StudyFileResponse>(StudyErrors.StudyNotFound);
        }

        Result<FileMetadata> metadata = FileMetadata.Create(command.FileName, command.ContentType, command.SizeBytes);
        if (metadata.IsFailure)
        {
            return Result.Failure<StudyFileResponse>(metadata.Error);
        }

        string expectedPrefix = BuildStudyKeyPrefix(userId, studyId);
        string expectedExtension = Path.GetExtension(metadata.Value.FileName).ToLowerInvariant();
        if (!IsValidStudyStorageKey(command.StorageKey, expectedPrefix, expectedExtension))
        {
            return Result.Failure<StudyFileResponse>(StudyErrors.InvalidStorageKey);
        }

        Result<StudyFile> fileResult = StudyFile.Create(study.Id, command.StorageKey, metadata.Value, _clock.UtcNow);
        if (fileResult.IsFailure)
        {
            return Result.Failure<StudyFileResponse>(fileResult.Error);
        }

        await _studyRepository.AddFileAsync(fileResult.Value, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success(ToFileResponse(fileResult.Value));
    }

    public async Task<Result<DownloadUrlResponse>> GetDownloadUrlAsync(
        Guid userId,
        Guid studyId,
        Guid fileId,
        CancellationToken ct)
    {
        Study? study = await _studyRepository.GetByIdWithFilesAsync(userId, studyId, ct);
        if (study is null)
        {
            return Result.Failure<DownloadUrlResponse>(StudyErrors.StudyNotFound);
        }

        StudyFile? file = study.Files.FirstOrDefault(f => f.Id == fileId);
        if (file is null)
        {
            return Result.Failure<DownloadUrlResponse>(StudyErrors.FileNotFound);
        }

        PresignedUrlResult presigned = await _fileStorageService.CreateDownloadUrlAsync(
            file.StorageKey,
            file.FileName,
            file.ContentType,
            ct);

        return Result.Success(new DownloadUrlResponse(presigned.Url, presigned.ExpiresInSeconds));
    }

    public async Task<Result> DeleteFileAsync(Guid userId, Guid studyId, Guid fileId, CancellationToken ct)
    {
        Study? study = await _studyRepository.GetByIdWithFilesAsync(userId, studyId, ct);
        if (study is null)
        {
            return Result.Failure(StudyErrors.StudyNotFound);
        }

        StudyFile? file = study.Files.FirstOrDefault(f => f.Id == fileId);
        if (file is null)
        {
            return Result.Failure(StudyErrors.FileNotFound);
        }

        await _fileStorageService.DeleteObjectAsync(file.StorageKey, ct);
        _studyRepository.RemoveFile(file);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    private static string BuildStudyKeyPrefix(Guid userId, Guid studyId) =>
        $"studies/{userId:N}/{studyId:N}/";

    private static bool IsValidStudyStorageKey(string? storageKey, string expectedPrefix, string expectedExtension)
    {
        if (string.IsNullOrWhiteSpace(storageKey)
            || !storageKey.StartsWith(expectedPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        string suffix = storageKey[expectedPrefix.Length..];
        if (suffix.Contains('/')
            || suffix.Contains('\\')
            || suffix.Contains("..", StringComparison.Ordinal)
            || suffix.Any(char.IsWhiteSpace)
            || !suffix.EndsWith(expectedExtension, StringComparison.Ordinal))
        {
            return false;
        }

        string guidPart = suffix[..^expectedExtension.Length];
        return guidPart.Length == 32 && Guid.TryParseExact(guidPart, "N", out _);
    }

    private static StudyDetailResponse ToDetail(Study study) =>
        new(
            study.Id,
            study.CategoryId,
            study.AppointmentId,
            study.StudyDate,
            study.Title,
            study.Notes,
            study.Tags,
            study.Files.OrderBy(f => f.UploadedAt).Select(ToFileResponse).ToArray(),
            study.CreatedAt);

    private static StudyFileResponse ToFileResponse(StudyFile file) =>
        new(file.Id, file.FileName, file.ContentType, file.SizeBytes, file.UploadedAt);
}
