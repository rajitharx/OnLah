using Microsoft.Extensions.Diagnostics.HealthChecks;
using OnLah.Infrastructure.Persistence;

namespace OnLah.Api.Health;

internal sealed partial class DatabaseHealthCheck(OnLahDbContext db, ILogger<DatabaseHealthCheck> logger) : IHealthCheck
{
    // Retry-on-failure keeps retrying an unreachable database, so the probe needs its own deadline.
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Deadline);

        try
        {
            if (await db.Database.CanConnectAsync(deadline.Token))
                return HealthCheckResult.Healthy();

            LogUnreachable();
            return HealthCheckResult.Unhealthy("Database is unreachable.");
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            LogTimedOut();
            return HealthCheckResult.Unhealthy("Database is unreachable.");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            LogCheckFailed(ex);
            return HealthCheckResult.Unhealthy("Database is unreachable.");
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database health check could not connect")]
    private partial void LogUnreachable();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database health check timed out")]
    private partial void LogTimedOut();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database health check failed")]
    private partial void LogCheckFailed(Exception exception);
}
