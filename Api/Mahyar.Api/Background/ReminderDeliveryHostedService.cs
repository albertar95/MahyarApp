using Mahyar.Application.Reminders;

namespace Mahyar.Api.Background;

/// <summary>
/// UC-43: every interval delivers the reminders that are due (an in-app notification each) and, about once an
/// hour, removes old notifications. Each run has its own scope; an error is logged and the next run goes on.
/// Setting "Reminders:DeliveryIntervalSeconds" to 0 or less turns the service off.
/// </summary>
public sealed class ReminderDeliveryHostedService : BackgroundService
{
    private const int DefaultIntervalSeconds = 30;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ReminderDeliveryHostedService> _logger;
    private readonly Mahyar.Api.Operations.MahyarMetrics _metrics;
    private DateTime _lastCleanupUtc = DateTime.MinValue;

    public ReminderDeliveryHostedService(
        IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<ReminderDeliveryHostedService> logger,
        Mahyar.Api.Operations.MahyarMetrics metrics)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
        _metrics = metrics;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seconds = _configuration.GetValue<int?>("Reminders:DeliveryIntervalSeconds") ?? DefaultIntervalSeconds;
        if (seconds <= 0)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reminder delivery run failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            int delivered;
            do
            {
                // a new scope per batch: after a conflict the context starts clean
                await using var scope = _scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<ReminderDeliveryService>();
                delivered = await service.DeliverDueAsync(cancellationToken);
                _metrics.RemindersDelivered(delivered);
            }
            while (delivered >= ReminderDeliveryService.BatchSize && !cancellationToken.IsCancellationRequested);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reminder delivery failed.");
        }

        // the cleanup does not depend on the delivery
        if (DateTime.UtcNow - _lastCleanupUtc > TimeSpan.FromHours(1))
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ReminderDeliveryService>().RemoveOldNotificationsAsync(cancellationToken);
                _lastCleanupUtc = DateTime.UtcNow;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Removing old notifications failed.");
            }
        }
    }
}
