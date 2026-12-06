using Microsoft.EntityFrameworkCore;
using Salvia.Application.Abstractions;
using Salvia.Domain.Auth;
using Salvia.Domain.Profile;
using Salvia.Domain.Studies;

namespace Salvia.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext, IUnitOfWork
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<MedicalProfile> MedicalProfiles => Set<MedicalProfile>();
    public DbSet<StudyCategory> StudyCategories => Set<StudyCategory>();
    public DbSet<Study> Studies => Set<Study>();
    public DbSet<StudyFile> StudyFiles => Set<StudyFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
