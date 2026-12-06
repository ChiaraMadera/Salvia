using Microsoft.EntityFrameworkCore;
using Salvia.Application.Abstractions;
using Salvia.Domain.Profile;

namespace Salvia.Infrastructure.Persistence.Repositories;

public sealed class MedicalProfileRepository : IMedicalProfileRepository
{
    private readonly AppDbContext _dbContext;

    public MedicalProfileRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<MedicalProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct) =>
        _dbContext.MedicalProfiles.FirstOrDefaultAsync(profile => profile.UserId == userId, ct);

    public async Task AddAsync(MedicalProfile profile, CancellationToken ct)
    {
        await _dbContext.MedicalProfiles.AddAsync(profile, ct);
    }
}
