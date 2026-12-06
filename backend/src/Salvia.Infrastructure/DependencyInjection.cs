using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Salvia.Application.Abstractions;
using Salvia.Application.Features.Auth;
using Salvia.Application.Features.Profile;
using Salvia.Application.Features.Studies;
using Salvia.Infrastructure.Persistence;
using Salvia.Infrastructure.Persistence.Repositories;
using Salvia.Infrastructure.Security;
using Salvia.Infrastructure.Storage;

namespace Salvia.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            IConfiguration resolvedConfiguration = serviceProvider.GetRequiredService<IConfiguration>();
            string connectionString = resolvedConfiguration.GetConnectionString("DefaultConnection") ?? string.Empty;
            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IUnitOfWork>(serviceProvider =>
            serviceProvider.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IMedicalProfileRepository, MedicalProfileRepository>();
        services.AddScoped<IStudyCategoryRepository, StudyCategoryRepository>();
        services.AddScoped<IStudyRepository, StudyRepository>();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IFileStorageService, CloudflareR2StorageService>();

        services.AddScoped<IValidator<LoginCommand>, LoginCommandValidator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IValidator<UpsertMedicalProfileCommand>, UpsertMedicalProfileCommandValidator>();
        services.AddScoped<IMedicalProfileService, MedicalProfileService>();
        services.AddScoped<IValidator<CreateStudyCategoryCommand>, CreateStudyCategoryCommandValidator>();
        services.AddScoped<IStudyCategoryService, StudyCategoryService>();
        services.AddScoped<IValidator<CreateStudyCommand>, CreateStudyCommandValidator>();
        services.AddScoped<IValidator<UpdateStudyCommand>, UpdateStudyCommandValidator>();
        services.AddScoped<IStudyService, StudyService>();

        services.AddScoped<DatabaseSeeder>();

        services.AddSingleton<IDatabaseHealthChecker>(serviceProvider =>
        {
            IConfiguration resolvedConfiguration = serviceProvider.GetRequiredService<IConfiguration>();
            string connectionString = resolvedConfiguration.GetConnectionString("DefaultConnection") ?? string.Empty;
            return new PostgreSqlHealthChecker(connectionString);
        });

        return services;
    }
}
