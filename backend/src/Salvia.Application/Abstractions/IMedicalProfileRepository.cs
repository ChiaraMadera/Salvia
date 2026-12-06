using Salvia.Domain.Profile;

namespace Salvia.Application.Abstractions;

public interface IMedicalProfileRepository
{
    Task<MedicalProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct);
    Task AddAsync(MedicalProfile profile, CancellationToken ct);
}
