namespace Salvia.Application.Abstractions;

public interface IDatabaseHealthChecker
{
    Task<bool> CanConnectAsync(CancellationToken ct);
}
