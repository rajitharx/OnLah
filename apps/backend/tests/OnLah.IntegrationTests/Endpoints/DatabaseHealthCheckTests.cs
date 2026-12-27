using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using OnLah.Api.Health;
using OnLah.Infrastructure.Persistence;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Endpoints;

public sealed class DatabaseHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_DatabaseUnreachable_ReturnsUnhealthyAndLogsAWarning()
    {
        var options = new DbContextOptionsBuilder<OnLahDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=onlah;Username=test;Password=test;Timeout=1")
            .Options;
        await using var db = new OnLahDbContext(options);
        var logger = new RecordingLogger<DatabaseHealthCheck>();

        var result = await new DatabaseHealthCheck(db, logger).CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Contains(logger.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("Database health check"));
    }
}
