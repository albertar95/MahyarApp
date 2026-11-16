using Mahyar.Application.Identity.Cleanup;

namespace Mahyar.Api.Background;

/// <summary>
/// Runs the abandoned-registration clean-up on a timer (decision D46). The first run is one interval after start, never at start-up (F64).
/// Each run uses its own scope. A failed run is logged and the next run still happens.
/// </summary>
public sealed class OrphanAccountCleanupHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OrphanAccountCleanupOptions _options;
    private readonly ILogger<OrphanAccountCleanupHostedService> _logger;

    public OrphanAccountCleanupHostedService(
        IServiceScopeFactory scopeFactory,
        OrphanAccountCleanupOptions options,
        ILogger<OrphanAccountCleanupHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // a zero or negative interval would make PeriodicTimer throw and stop the host: treat it as disabled
        if (!_options.Enabled || _options.Interval <= TimeSpan.Zero)
        {
            return;
        }

        using var timer = new PeriodicTimer(_options.Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var cleanup = scope.ServiceProvider.GetRequiredService<OrphanAccountCleanup>();
                var result = await cleanup.RunOnceAsync(stoppingToken);

                _logger.LogInformation(
                    "Orphan account clean-up: {Found} found, {AccountsRemoved} accounts and {UsersRemoved} users removed, stopped on error: {StoppedOnError}",
                    result.Found,
                    result.AccountsRemoved,
                    result.UsersRemoved,
                    result.StoppedOnError);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Orphan account clean-up run failed.");
            }
        }
    }
}
