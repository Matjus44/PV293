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
        
        // default to checking every hour, configurable via settings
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
    }

    private async Task CheckForExpiredCalibrationsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
        var publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        var now = DateTime.UtcNow;

        // find equipment with expired calibrations that are still marked as operational
        var expiredEquipment = await context.Equipment
            .Where(e => !e.IsDecommissioned
                        && e.Status == EquipmentStatus.Operational
                        && e.CalibrationValidUntil.HasValue
                        && e.CalibrationValidUntil.Value <= now)
            .ToListAsync(cancellationToken);

        if (expiredEquipment.Count == 0)
        {
            _logger.LogDebug("No expired calibrations found");
            return;
        }

        _logger.LogWarning("Found {Count} equipment with expired calibrations", expiredEquipment.Count);

        foreach (var equipment in expiredEquipment)
        {
            _logger.LogWarning(
                "Equipment {Identifier} ({Id}) has expired calibration (expired at {ExpiredAt})",
                equipment.Identifier, equipment.Id, equipment.CalibrationValidUntil);

            // update status to Flagged (not Offline per event storming)
            equipment.Status = EquipmentStatus.Flagged;
            equipment.UpdatedAt = DateTime.UtcNow;

            await publishEndpoint.Publish(new CalibrationExpired
            {
                EquipmentId = equipment.Id
            }, cancellationToken);

            await publishEndpoint.Publish(new CalibrationInvalidated
            {
                EquipmentId = equipment.Id,
                ExpiredAt = equipment.CalibrationValidUntil!.Value
            }, cancellationToken);

            await publishEndpoint.Publish(new EquipmentFlagged
            {
                EquipmentId = equipment.Id,
                Reason = "Calibration expired",
                ConsecutiveFailureCount = equipment.ConsecutiveFailureCount
            }, cancellationToken);

            await publishEndpoint.Publish(new EquipmentStatusChanged
            {
                EquipmentId = equipment.Id,
                Identifier = equipment.Identifier,
                Status = equipment.Status,
                CalibrationValidUntil = equipment.CalibrationValidUntil
            }, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}