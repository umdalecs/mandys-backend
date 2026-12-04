using Mandys.Application.Services.Interfaces;

namespace Mandys.Api.Services;

public class EmployeeDiscountCodeRotationService(
    IServiceScopeFactory scopeFactory,
    ILogger<EmployeeDiscountCodeRotationService> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await EnsureValidCodeSafeAsync(stoppingToken);

        using var timer = new PeriodicTimer(CheckInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await EnsureValidCodeSafeAsync(stoppingToken);
        }
    }

    private async Task EnsureValidCodeSafeAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var discountService = scope.ServiceProvider.GetRequiredService<IEmployeeDiscountService>();
            await discountService.EnsureValidCodeAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error while ensuring or rotating the weekly employee discount code.");
        }
    }
}
