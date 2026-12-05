using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Salvia.Application.Abstractions;
using Salvia.Domain.Auth;
using Salvia.Domain.Common;

namespace Salvia.Infrastructure.Persistence;

public sealed class DatabaseSeeder
{
    private readonly AppDbContext _dbContext;
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;
    private readonly IConfiguration _configuration;

    public DatabaseSeeder(
        AppDbContext dbContext,
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IClock clock,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _userRepository = userRepository;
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
        User? existingUser = await _userRepository.GetByEmailAsync(normalizedEmail, ct);
        if (existingUser is not null)
        {
            return;
        }

        string passwordHash = _passwordHasher.Hash(seedPassword);
        Result<User> userResult = User.Create(normalizedEmail, passwordHash, _clock.UtcNow);
        if (userResult.IsFailure)
        {
            throw new InvalidOperationException($"Failed to seed owner user: {userResult.Error.Message}");
        }

        await _userRepository.AddAsync(userResult.Value, ct);
        await _dbContext.SaveChangesAsync(ct);
    }
}
