using Microsoft.EntityFrameworkCore;
using Salvia.Application.Abstractions;
using Salvia.Domain.Studies;

namespace Salvia.Infrastructure.Persistence.Repositories;

public sealed class StudyCategoryRepository : IStudyCategoryRepository
{
    private readonly AppDbContext _dbContext;

    public StudyCategoryRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<StudyCategory>> ListByUserIdAsync(Guid userId, CancellationToken ct) =>
        await _dbContext.StudyCategories
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

    public Task<StudyCategory?> GetByIdAsync(Guid userId, Guid categoryId, CancellationToken ct) =>
        _dbContext.StudyCategories
            .FirstOrDefaultAsync(c => c.UserId == userId && c.Id == categoryId, ct);

    public Task<StudyCategory?> GetBySlugAsync(Guid userId, string slug, CancellationToken ct) =>
        _dbContext.StudyCategories
            .FirstOrDefaultAsync(c => c.UserId == userId && c.Slug == slug, ct);

    public async Task AddAsync(StudyCategory category, CancellationToken ct)
    {
        await _dbContext.StudyCategories.AddAsync(category, ct);
    }
}

public sealed class StudyRepository : IStudyRepository
{
    private readonly AppDbContext _dbContext;

    public StudyRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Study>> ListAsync(Guid userId, StudyListFilter filter, CancellationToken ct)
    {
        IQueryable<Study> query = _dbContext.Studies
            .AsNoTracking()
            .Include(s => s.Files)
            .Where(s => s.UserId == userId);

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(s => s.CategoryId == filter.CategoryId.Value);
        }

        if (filter.From.HasValue)
        {
            query = query.Where(s => s.StudyDate >= filter.From.Value);
        }

        if (filter.To.HasValue)
        {
            query = query.Where(s => s.StudyDate <= filter.To.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            string pattern = $"%{filter.Search.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.Title, pattern)
                || (s.Notes != null && EF.Functions.ILike(s.Notes, pattern))
                || EF.Functions.ILike(string.Join(" ", s.Tags), pattern));
        }

        return await query
            .OrderByDescending(s => s.StudyDate)
            .ThenByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
    }

    public Task<Study?> GetByIdWithFilesAsync(Guid userId, Guid studyId, CancellationToken ct) =>
        _dbContext.Studies
            .Include(s => s.Files)
            .FirstOrDefaultAsync(s => s.UserId == userId && s.Id == studyId, ct);

    public async Task AddAsync(Study study, CancellationToken ct)
    {
        await _dbContext.Studies.AddAsync(study, ct);
    }

    public async Task AddFileAsync(StudyFile file, CancellationToken ct)
    {
        await _dbContext.StudyFiles.AddAsync(file, ct);
    }

    public void Remove(Study study)
    {
        _dbContext.Studies.Remove(study);
    }

    public void RemoveFile(StudyFile file)
    {
        _dbContext.StudyFiles.Remove(file);
    }
}
