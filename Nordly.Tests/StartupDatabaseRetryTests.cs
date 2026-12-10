using Microsoft.Extensions.Logging.Abstractions;
using Nordly.Web.Services;
using Npgsql;
using NUnit.Framework;

namespace Nordly.Tests;

public class StartupDatabaseRetryTests
{
    [Test]
    public async Task ExecuteAsync_Retries_Npgsql_Timeout_And_Succeeds()
    {
        var attempts = 0;
        await StartupDatabaseRetry.ExecuteAsync(() =>
        {
            if (++attempts < 3)
                throw new NpgsqlException("Connection timed out", new TimeoutException());
            return Task.CompletedTask;
        }, NullLogger.Instance, TimeSpan.Zero);

        Assert.That(attempts, Is.EqualTo(3));
    }

    [Test]
    public async Task ExecuteAsync_Stops_After_Three_Attempts()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<TimeoutException>(() =>
            StartupDatabaseRetry.ExecuteAsync(() =>
            {
                attempts++;
                throw new TimeoutException();
            }, NullLogger.Instance, TimeSpan.Zero));

        Assert.That(attempts, Is.EqualTo(3));
    }

    [Test]
    public async Task ExecuteAsync_Does_Not_Retry_Pending_Migrations()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            StartupDatabaseRetry.ExecuteAsync(() =>
            {
                attempts++;
                throw new InvalidOperationException("Database migrations are pending.");
            }, NullLogger.Instance, TimeSpan.Zero));

        Assert.That(attempts, Is.EqualTo(1));
    }

    [Test]
    public async Task ExecuteAsync_Does_Not_Retry_NonTransient_Postgres_Error()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<PostgresException>(() =>
            StartupDatabaseRetry.ExecuteAsync(() =>
            {
                attempts++;
                throw new PostgresException("Invalid password", "FATAL", "FATAL", "28P01");
            }, NullLogger.Instance, TimeSpan.Zero));

        Assert.That(attempts, Is.EqualTo(1));
    }
}
