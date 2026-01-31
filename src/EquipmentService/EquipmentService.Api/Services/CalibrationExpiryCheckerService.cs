using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Services;

public class CalibrationExpiryCheckerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CalibrationExpiryCheckerService> _logger;
    private readonly TimeSpan _checkInterval;

    public CalibrationExpiryCheckerService(
        IServiceScopeFactory scopeFactory,
        ILogger<CalibrationExpiryCheckerService> logger,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var intervalMinutes = configuration.GetValue<int>("CalibrationExpiryCheckIntervalMinutes", 60);
        _checkInterval = TimeSpan.FromMinutes(intervalMinutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Calibration Expiry Checker Service started. Check interval: {Interval}",
            _checkInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckForExpiredCalibrationsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking for expired calibrations");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        _logger.LogInformation("Calibration Expiry Checker Service stopped");
    }

    private async Task CheckForExpiredCalibrationsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
        var publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        var now = DateTime.UtcNow;

        // find operational equipment with expired calibrations
        var expiredEquipment = await context.Equipment
            .Where(e => !e.IsDecommissioned)
            .Where(e => e.Status == EquipmentStatus.Operational)
            .Where(e => e.CalibrationValidUntil != null)
            .Where(e => e.CalibrationValidUntil <= now)
            .ToListAsync(cancellationToken);

        if (expiredEquipment.Count == 0)
        {
            _logger.LogDebug("No expired calibrations found");
            return;
        }

        _logger.LogInformation(
            "Found {Count} equipment with expired calibrations",
            expiredEquipment.Count);

        foreach (var equipment in expiredEquipment)
        {
            _logger.LogWarning(
                "Equipment {Identifier} calibration expired at {ExpiredAt}",
                equipment.Identifier, equipment.CalibrationValidUntil);

            await publishEndpoint.Publish(new CalibrationExpired
            {
                EquipmentId = equipment.Id
            });
        }
    }
}