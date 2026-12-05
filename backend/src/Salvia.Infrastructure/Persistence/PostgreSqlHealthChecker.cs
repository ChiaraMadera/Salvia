using Npgsql;
using Salvia.Application.Abstractions;

namespace Salvia.Infrastructure.Persistence;

public sealed class PostgreSqlHealthChecker : IDatabaseHealthChecker
{
    private readonly string _connectionString;

    public PostgreSqlHealthChecker(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<bool> CanConnectAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return false;
        }

        try
        {
            await using NpgsqlConnection connection = new(_connectionString);
            await connection.OpenAsync(ct);

            await using NpgsqlCommand command = new("SELECT 1", connection);
            object? result = await command.ExecuteScalarAsync(ct);
            return result is not null;
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or TimeoutException)
        {
            return false;
        }
    }
}
