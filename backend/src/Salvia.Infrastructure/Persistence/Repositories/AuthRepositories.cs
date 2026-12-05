using Microsoft.EntityFrameworkCore;
using Salvia.Application.Abstractions;
using Salvia.Domain.Auth;

namespace Salvia.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _dbContext;

    public UserRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        _dbContext.Users.FirstOrDefaultAsync(user => user.Email == normalizedEmail, ct);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _dbContext.Users.FirstOrDefaultAsync(user => user.Id == id, ct);

    public async Task AddAsync(User user, CancellationToken ct)
    {
        await _dbContext.Users.AddAsync(user, ct);
    }
}

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _dbContext;

    public RefreshTokenRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken ct) =>
        _dbContext.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash, ct);

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken ct)
    {
        await _dbContext.RefreshTokens.AddAsync(refreshToken, ct);
    }
}
