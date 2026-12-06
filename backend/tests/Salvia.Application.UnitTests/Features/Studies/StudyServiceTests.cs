using FluentAssertions;
using Salvia.Application.Abstractions;
using Salvia.Application.Features.Studies;
using Salvia.Domain.Common;
using Salvia.Domain.Studies;

namespace Salvia.Application.UnitTests.Features.Studies;

public sealed class StudyServiceTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 5, 21, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task RequestUploadUrlAsync_WithDisallowedFile_RejectsWithoutCallingStorage()
    {
        Guid userId = Guid.NewGuid();
        StudyCategory category = StudyCategory.Create(userId, "Análisis de sangre", "bloodwork").Value;
        Study study = Study.Create(userId, category.Id, null, new DateOnly(2026, 12, 1), "Lab", null, null, FixedNow).Value;
        FakeStorage storage = new();
        StudyService service = new(
            new FakeStudyRepo(study),
            new FakeCategoryRepo(category),
            storage,
            new FakeUow(),
            new FakeClock(FixedNow));

        Result<UploadUrlResponse> result = await service.RequestUploadUrlAsync(
            userId,
            study.Id,
            new RequestUploadUrlCommand("virus.exe", "application/x-msdownload", 1024),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
        storage.UploadUrlCalls.Should().Be(0);
    }

    [Fact]
    public async Task ConfirmFileUploadAsync_WithMismatchedStorageKeyPrefix_ReturnsValidationError()
    {
        Guid userId = Guid.NewGuid();
        StudyCategory category = StudyCategory.Create(userId, "Análisis de sangre", "bloodwork").Value;
        Study study = Study.Create(userId, category.Id, null, new DateOnly(2026, 12, 1), "Lab", null, null, FixedNow).Value;
        StudyService service = new(
            new FakeStudyRepo(study),
            new FakeCategoryRepo(category),
            new FakeStorage(),
            new FakeUow(),
            new FakeClock(FixedNow));

        Result<StudyFileResponse> result = await service.ConfirmFileUploadAsync(
            userId,
            study.Id,
            new ConfirmStudyFileCommand("studies/other-user/other-study/file.pdf", "lab.pdf", "application/pdf", 2048),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("StudyFile.InvalidStorageKey");
    }

    [Fact]
    public async Task ConfirmFileUploadAsync_WithPathTraversalStorageKey_ReturnsValidationError()
    {
        Guid userId = Guid.NewGuid();
        StudyCategory category = StudyCategory.Create(userId, "Análisis de sangre", "bloodwork").Value;
        Study study = Study.Create(userId, category.Id, null, new DateOnly(2026, 12, 1), "Lab", null, null, FixedNow).Value;
        StudyService service = new(
            new FakeStudyRepo(study),
            new FakeCategoryRepo(category),
            new FakeStorage(),
            new FakeUow(),
            new FakeClock(FixedNow));

        string traversalKey = $"studies/{userId:N}/{study.Id:N}/../../other-user/other-study/file.pdf";
        Result<StudyFileResponse> result = await service.ConfirmFileUploadAsync(
            userId,
            study.Id,
            new ConfirmStudyFileCommand(traversalKey, "lab.pdf", "application/pdf", 2048),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("StudyFile.InvalidStorageKey");
    }

    private sealed class FakeStudyRepo(params Study[] studies) : IStudyRepository
    {
        private readonly List<Study> _studies = [.. studies];
        public Task<IReadOnlyList<Study>> ListAsync(Guid userId, StudyListFilter filter, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Study>>(_studies);
        public Task<Study?> GetByIdWithFilesAsync(Guid userId, Guid studyId, CancellationToken ct) =>
            Task.FromResult(_studies.FirstOrDefault(s => s.UserId == userId && s.Id == studyId));
        public Task AddAsync(Study study, CancellationToken ct) { _studies.Add(study); return Task.CompletedTask; }
        public Task AddFileAsync(StudyFile file, CancellationToken ct) => Task.CompletedTask;
        public void Remove(Study study) => _studies.Remove(study);
        public void RemoveFile(StudyFile file) { }
    }

    private sealed class FakeCategoryRepo(params StudyCategory[] categories) : IStudyCategoryRepository
    {
        private readonly List<StudyCategory> _categories = [.. categories];
        public Task<IReadOnlyList<StudyCategory>> ListByUserIdAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<StudyCategory>>(_categories);
        public Task<StudyCategory?> GetByIdAsync(Guid userId, Guid categoryId, CancellationToken ct) =>
            Task.FromResult(_categories.FirstOrDefault(c => c.UserId == userId && c.Id == categoryId));
        public Task<StudyCategory?> GetBySlugAsync(Guid userId, string slug, CancellationToken ct) =>
            Task.FromResult(_categories.FirstOrDefault(c => c.UserId == userId && c.Slug == slug));
        public Task AddAsync(StudyCategory category, CancellationToken ct) { _categories.Add(category); return Task.CompletedTask; }
    }

    private sealed class FakeStorage : IFileStorageService
    {
        public int UploadUrlCalls { get; private set; }
        public Task<PresignedUrlResult> CreateUploadUrlAsync(string storageKey, string contentType, long sizeBytes, CancellationToken ct)
        {
            UploadUrlCalls++;
            return Task.FromResult(new PresignedUrlResult($"https://r2.test/upload/{storageKey}", 300));
        }
        public Task<PresignedUrlResult> CreateDownloadUrlAsync(string storageKey, string fileName, string contentType, CancellationToken ct) =>
            Task.FromResult(new PresignedUrlResult($"https://r2.test/download/{storageKey}", 300));
        public Task DeleteObjectAsync(string storageKey, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeUow : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken ct) => Task.FromResult(1);
    }

    private sealed class FakeClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow { get; } = now;
    }
}
