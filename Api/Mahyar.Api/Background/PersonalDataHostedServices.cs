using Mahyar.Application.Identity.PersonalData;

namespace Mahyar.Api.Background;

/// <summary>
/// UC-55: removes expired exports and builds pending ones. Each export uses its own scope, so one failure does not
/// affect the others.
/// </summary>
public sealed class DataExportHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly PersonalDataOptions _options;
    private readonly ILogger<DataExportHostedService> _logger;

    public DataExportHostedService(
        IServiceScopeFactory scopeFactory,
        PersonalDataOptions options,
        ILogger<DataExportHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // a zero or negative interval would make PeriodicTimer throw and stop the host: treat it as disabled
        if (_options.ExportInterval <= TimeSpan.Zero)
        {
            return;
        }

        using var timer = new PeriodicTimer(_options.ExportInterval);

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
                _logger.LogError(ex, "Data export run failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> pending;
        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            var processor = scope.ServiceProvider.GetRequiredService<DataExportProcessor>();
            await processor.DeleteExpiredAsync(cancellationToken);
            pending = await processor.ListPendingAsync(cancellationToken);
        }

        foreach (var exportId in pending)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<DataExportProcessor>();
                await processor.ProcessAsync(
                    exportId,
                    ex => _logger.LogError(ex, "Data export {ExportId} failed.", exportId),
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Data export {ExportId} could not be saved.", exportId);
            }
        }
    }
}

/// <summary>UC-56: deletes users whose grace period has ended. A failed user is retried by the next run.</summary>
public sealed class AccountDeletionHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly PersonalDataOptions _options;
    private readonly ILogger<AccountDeletionHostedService> _logger;

    public AccountDeletionHostedService(
        IServiceScopeFactory scopeFactory,
        PersonalDataOptions options,
        ILogger<AccountDeletionHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.DeletionInterval <= TimeSpan.Zero)
        {
            return;
        }

        using var timer = new PeriodicTimer(_options.DeletionInterval);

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
                _logger.LogError(ex, "Account deletion run failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Mahyar.Domain.SharedKernel.UserId> due;
        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            due = await scope.ServiceProvider.GetRequiredService<AccountDeletionProcessor>().ListDueAsync(cancellationToken);
        }

        foreach (var userId in due)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AccountDeletionProcessor>().DeleteAsync(userId, cancellationToken);
                _logger.LogInformation("Account of user {UserId} deleted.", userId.Value);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Deleting the account of user {UserId} failed; it will be retried.", userId.Value);
            }
        }
    }
}
