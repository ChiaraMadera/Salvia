using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Salvia.Application.Abstractions;
using Salvia.Infrastructure.Persistence;

namespace Salvia.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IDatabaseHealthChecker>(serviceProvider =>
        {
            IConfiguration resolvedConfiguration = serviceProvider.GetRequiredService<IConfiguration>();
            string connectionString = resolvedConfiguration.GetConnectionString("DefaultConnection") ?? string.Empty;
            return new PostgreSqlHealthChecker(connectionString);
        });

        return services;
    }
}
