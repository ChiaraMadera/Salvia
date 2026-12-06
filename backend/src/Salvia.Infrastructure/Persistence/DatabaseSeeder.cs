using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Salvia.Application.Abstractions;
using Salvia.Domain.Auth;
using Salvia.Domain.Common;
using Salvia.Domain.Studies;

namespace Salvia.Infrastructure.Persistence;

public sealed class DatabaseSeeder
{
    private static readonly (string Name, string Slug)[] DefaultStudyCategories =
    [
        ("Análisis de sangre", "bloodwork"),
        ("Ecografía", "ultrasound"),
        ("Orina", "urine"),
        ("Otros", "other"),
    ];

    private readonly AppDbContext _dbContext;
    private readonly IUserRepository _userRepository;
    private readonly IStudyCategoryRepository _studyCategoryRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;
    private readonly IConfiguration _configuration;

    public DatabaseSeeder(
        AppDbContext dbContext,
        IUserRepository userRepository,
        IStudyCategoryRepository studyCategoryRepository,
        IPasswordHasher passwordHasher,
        IClock clock,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _userRepository = userRepository;
        _studyCategoryRepository = studyCategoryRepository;
        _passwordHasher = passwordHasher;
        _clock = clock;
        _configuration = configuration;
    }

    public async Task MigrateAndSeedAsync(CancellationToken ct)
    {
        await _dbContext.Database.MigrateAsync(ct);

        string? seedEmail = _configuration["Seed:Email"];
        string? seedPassword = _configuration["Seed:Password"];

        if (string.IsNullOrWhiteSpace(seedEmail) || string.IsNullOrWhiteSpace(seedPassword))
        {
            return;
        }

        string normalizedEmail = User.NormalizeEmail(seedEmail);
        User? owner = await _userRepository.GetByEmailAsync(normalizedEmail, ct);
        if (owner is null)
        {
            string passwordHash = _passwordHasher.Hash(seedPassword);
            Result<User> userResult = User.Create(normalizedEmail, passwordHash, _clock.UtcNow);
            if (userResult.IsFailure)
            {
                throw new InvalidOperationException($"Failed to seed owner user: {userResult.Error.Message}");
            }

            owner = userResult.Value;
            await _userRepository.AddAsync(owner, ct);
            await _dbContext.SaveChangesAsync(ct);
        }

        await SeedDefaultStudyCategoriesAsync(owner.Id, ct);
    }

    private async Task SeedDefaultStudyCategoriesAsync(Guid userId, CancellationToken ct)
    {
        bool addedAny = false;
        foreach ((string name, string slug) in DefaultStudyCategories)
        {
            StudyCategory? existing = await _studyCategoryRepository.GetBySlugAsync(userId, slug, ct);
            if (existing is not null)
            {
                continue;
            }

            Result<StudyCategory> category = StudyCategory.Create(userId, name, slug);
            if (category.IsSuccess)
            {
                await _studyCategoryRepository.AddAsync(category.Value, ct);
                addedAny = true;
            }
        }

        if (addedAny)
        {
            await _dbContext.SaveChangesAsync(ct);
        }
    }
}
