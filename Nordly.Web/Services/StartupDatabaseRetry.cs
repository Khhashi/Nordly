using Npgsql;

namespace Nordly.Web.Services;

/// <summary>Retries temporary database connection failures during startup only.</summary>
public static class StartupDatabaseRetry
{
    public static async Task ExecuteAsync(Func<Task> operation, ILogger logger, TimeSpan initialDelay)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await operation();
                return;
            }
            catch (Exception exception) when (
                attempt < maxAttempts &&
                (exception is TimeoutException || exception is NpgsqlException { IsTransient: true }))
            {
                var delay = initialDelay * attempt;
                // Do not log connection strings or exception details that could contain credentials.
                logger.LogWarning(
                    "Temporary database failure during startup (attempt {Attempt}/{MaxAttempts}). Retrying in {DelaySeconds} seconds.",
                    attempt, maxAttempts, delay.TotalSeconds);
                await Task.Delay(delay);
            }
        }
    }
}
