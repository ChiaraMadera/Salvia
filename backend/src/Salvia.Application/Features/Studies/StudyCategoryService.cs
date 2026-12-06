using Salvia.Application.Abstractions;
using Salvia.Domain.Common;
using Salvia.Domain.Studies;

namespace Salvia.Application.Features.Studies;

public interface IStudyCategoryService
{
    Task<IReadOnlyList<StudyCategoryResponse>> ListAsync(Guid userId, CancellationToken ct);
    Task<Result<StudyCategoryResponse>> CreateAsync(Guid userId, CreateStudyCategoryCommand command, CancellationToken ct);
}

public sealed class StudyCategoryService : IStudyCategoryService
{
    private readonly IStudyCategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StudyCategoryService(IStudyCategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<StudyCategoryResponse>> ListAsync(Guid userId, CancellationToken ct)
    {
        IReadOnlyList<StudyCategory> categories = await _categoryRepository.ListByUserIdAsync(userId, ct);
        return categories
            .Select(category => new StudyCategoryResponse(category.Id, category.Name, category.Slug))
            .ToArray();
    }

    public async Task<Result<StudyCategoryResponse>> CreateAsync(
        Guid userId,
        CreateStudyCategoryCommand command,
        CancellationToken ct)
    {
        Result<StudyCategory> created = StudyCategory.Create(userId, command.Name);
        if (created.IsFailure)
        {
            return Result.Failure<StudyCategoryResponse>(created.Error);
        }

        StudyCategory? duplicate = await _categoryRepository.GetBySlugAsync(userId, created.Value.Slug, ct);
        if (duplicate is not null)
        {
            return Result.Failure<StudyCategoryResponse>(StudyErrors.CategoryAlreadyExists);
        }

        await _categoryRepository.AddAsync(created.Value, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new StudyCategoryResponse(created.Value.Id, created.Value.Name, created.Value.Slug));
    }
}
