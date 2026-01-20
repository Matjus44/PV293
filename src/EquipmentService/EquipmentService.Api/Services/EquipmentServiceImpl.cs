using Microsoft.EntityFrameworkCore;
using MassTransit;
using EquipmentService.Api.Domain.Entities;
using EquipmentService.Api.DTOs.Requests;
using EquipmentService.Api.DTOs.Responses;
using EquipmentService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace EquipmentService.Api.Services;

public class EquipmentServiceImpl : IEquipmentService
{
    private readonly EquipmentDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<EquipmentServiceImpl> _logger;
    private readonly int _consecutiveFailureThreshold;

    public EquipmentServiceImpl(
        EquipmentDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<EquipmentServiceImpl> logger,
        IConfiguration configuration)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
        _consecutiveFailureThreshold = configuration.GetValue<int>("ConsecutiveFailureThreshold", 5);
    }

    // equipment CRUD

    public async Task<EquipmentResponse> RegisterEquipmentAsync(RegisterEquipmentRequest request)
    {
        // check for duplicate identifier
        var existingEquipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Identifier == request.Identifier);
        
        if (existingEquipment != null)
        {
            throw new InvalidOperationException($"Equipment with identifier '{request.Identifier}' already exists.");
        }

        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            Identifier = request.Identifier,
            Name = request.Name,
            Type = request.Type,
            Location = request.Location,
            Status = EquipmentStatus.Operational,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Equipment.Add(equipment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Registered new equipment: {Identifier} ({Id})", equipment.Identifier, equipment.Id);

        await _publishEndpoint.Publish(new EquipmentRegistered
        {
            EquipmentId = equipment.Id,
            Identifier = equipment.Identifier,
            Name = equipment.Name,
            Type = equipment.Type,
            Location = equipment.Location,
            Status = equipment.Status
        });

        return MapToResponse(equipment);
    }

    public async Task<EquipmentResponse?> GetEquipmentByIdAsync(Guid id)
    {
        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDecommissioned);

        return equipment == null ? null : MapToResponse(equipment);
    }

    public async Task<EquipmentDetailResponse?> GetEquipmentDetailByIdAsync(Guid id)
    {
        var equipment = await _context.Equipment
            .Include(e => e.CalibrationRecords.OrderByDescending(c => c.CalibratedAt))
            .Include(e => e.MaintenanceEvents.OrderByDescending(m => m.StartedAt))
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDecommissioned);

        return equipment == null ? null : MapToDetailResponse(equipment);
    }

    public async Task<IEnumerable<EquipmentResponse>> GetAllEquipmentAsync(bool includeDecommissioned = false)
    {
        var query = _context.Equipment.AsQueryable();
        
        if (!includeDecommissioned)
        {
            query = query.Where(e => !e.IsDecommissioned);
        }

        var equipment = await query.OrderBy(e => e.Identifier).ToListAsync();
        return equipment.Select(MapToResponse);
    }

    public async Task<EquipmentResponse?> UpdateEquipmentAsync(Guid id, UpdateEquipmentRequest request)
    {
        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDecommissioned);

        if (equipment == null)
        {
            return null;
        }

        // check for duplicate identifier (if changed)
        if (equipment.Identifier != request.Identifier)
        {
            var existingEquipment = await _context.Equipment
                .FirstOrDefaultAsync(e => e.Identifier == request.Identifier && e.Id != id);
            
            if (existingEquipment != null)
            {
                throw new InvalidOperationException($"Equipment with identifier '{request.Identifier}' already exists.");
            }
        }

        equipment.Identifier = request.Identifier;
        equipment.Name = request.Name;
        equipment.Location = request.Location;
        equipment.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated equipment: {Identifier} ({Id})", equipment.Identifier, equipment.Id);

        await _publishEndpoint.Publish(new EquipmentUpdated
        {
            EquipmentId = equipment.Id,
            Identifier = equipment.Identifier,
            Name = equipment.Name,
            Location = equipment.Location
        });

        return MapToResponse(equipment);
    }

    public async Task<bool> DecommissionEquipmentAsync(Guid id)
    {
        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDecommissioned);

        if (equipment == null)
        {
            return false;
        }

        equipment.Decommission();
        await _context.SaveChangesAsync();

        _logger.LogInformation("Decommissioned equipment: {Identifier} ({Id})", equipment.Identifier, equipment.Id);

        await _publishEndpoint.Publish(new EquipmentDecommissioned
        {
            EquipmentId = equipment.Id
        });

        return true;
    }

    // calibration

    public async Task<CalibrationRecordResponse?> RecordCalibrationAsync(Guid equipmentId, RecordCalibrationRequest request)
    {
        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == equipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            return null;
        }

        var calibrationRecord = new CalibrationRecord
        {
            Id = Guid.NewGuid(),
            EquipmentId = equipmentId,
            CalibratedAt = request.CalibratedAt ?? DateTime.UtcNow,
            CalibratedBy = request.CalibratedBy,
            ValidUntil = request.ValidUntil,
            CertificateReference = request.CertificateReference,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow
        };

        _context.CalibrationRecords.Add(calibrationRecord);

        equipment.UpdateCalibrationValidity(request.ValidUntil);
        
        // if equipment was flagged or in maintenance, consider marking it operational
        
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Recorded calibration for equipment {Identifier}: valid until {ValidUntil}",
            equipment.Identifier, request.ValidUntil);

        await _publishEndpoint.Publish(new CalibrationRecorded
        {
            EquipmentId = equipment.Id,
            CalibrationRecordId = calibrationRecord.Id,
            CalibratedAt = calibrationRecord.CalibratedAt,
            CalibratedBy = calibrationRecord.CalibratedBy,
            ValidUntil = calibrationRecord.ValidUntil,
            CertificateReference = calibrationRecord.CertificateReference
        });

        await _publishEndpoint.Publish(new EquipmentStatusChanged
        {
            EquipmentId = equipment.Id,
            Identifier = equipment.Identifier,
            Status = equipment.Status,
            CalibrationValidUntil = equipment.CalibrationValidUntil
        });

        return MapToCalibrationResponse(calibrationRecord);
    }

    // maintenance

    public async Task<MaintenanceEventResponse?> StartMaintenanceAsync(Guid equipmentId, StartMaintenanceRequest request)
    {
        var equipment = await _context.Equipment
            .Include(e => e.MaintenanceEvents)
            .FirstOrDefaultAsync(e => e.Id == equipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            return null;
        }

        // check if there is already an active maintenance event
        var activeMaintenanceEvent = equipment.MaintenanceEvents.FirstOrDefault(m => m.IsInProgress);
        if (activeMaintenanceEvent != null)
        {
            throw new InvalidOperationException(
                $"Equipment {equipment.Identifier} already has an active maintenance event.");
        }

        var maintenanceEvent = new MaintenanceEvent
        {
            Id = Guid.NewGuid(),
            EquipmentId = equipmentId,
            Type = request.Type,
            StartedAt = DateTime.UtcNow,
            PerformedBy = request.PerformedBy,
            Description = request.Description,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow
        };

        _context.MaintenanceEvents.Add(maintenanceEvent);

        equipment.StartMaintenance();
        
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Started {Type} maintenance for equipment {Identifier}",
            request.Type, equipment.Identifier);

        await _publishEndpoint.Publish(new MaintenanceStarted
        {
            EquipmentId = equipment.Id,
            MaintenanceEventId = maintenanceEvent.Id,
            MaintenanceType = maintenanceEvent.Type,
            PerformedBy = maintenanceEvent.PerformedBy
        });

        await _publishEndpoint.Publish(new EquipmentStatusChanged
        {
            EquipmentId = equipment.Id,
            Identifier = equipment.Identifier,
            Status = equipment.Status,
            CalibrationValidUntil = equipment.CalibrationValidUntil
        });

        return MapToMaintenanceResponse(maintenanceEvent);
    }

    public async Task<MaintenanceEventResponse?> CompleteMaintenanceAsync(Guid equipmentId, CompleteMaintenanceRequest request)
    {
        var equipment = await _context.Equipment
            .Include(e => e.MaintenanceEvents)
            .FirstOrDefaultAsync(e => e.Id == equipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            return null;
        }

        // find the active maintenance event
        var activeMaintenanceEvent = equipment.MaintenanceEvents.FirstOrDefault(m => m.IsInProgress);
        if (activeMaintenanceEvent == null)
        {
            throw new InvalidOperationException(
                $"Equipment {equipment.Identifier} has no active maintenance event to complete.");
        }

        activeMaintenanceEvent.Complete(request.Notes);

        if (request.MarkAsOperational)
        {
            equipment.MarkAsOperational();
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Completed maintenance for equipment {Identifier}, marked operational: {MarkAsOperational}",
            equipment.Identifier, request.MarkAsOperational);

        await _publishEndpoint.Publish(new MaintenanceCompleted
        {
            EquipmentId = equipment.Id,
            MaintenanceEventId = activeMaintenanceEvent.Id
        });

        if (request.MarkAsOperational)
        {
            await _publishEndpoint.Publish(new EquipmentOperational
            {
                EquipmentId = equipment.Id
            });

            await _publishEndpoint.Publish(new EquipmentStatusChanged
            {
                EquipmentId = equipment.Id,
                Identifier = equipment.Identifier,
                Status = equipment.Status,
                CalibrationValidUntil = equipment.CalibrationValidUntil
            });
        }

        return MapToMaintenanceResponse(activeMaintenanceEvent);
    }

    // status management

    public async Task<IEnumerable<FlaggedEquipmentResponse>> GetFlaggedEquipmentAsync()
    {
        var flaggedEquipment = await _context.Equipment
            .Where(e => e.Status == EquipmentStatus.Flagged && !e.IsDecommissioned)
            .OrderByDescending(e => e.ConsecutiveFailureCount)
            .ToListAsync();

        return flaggedEquipment.Select(e => new FlaggedEquipmentResponse
        {
            Id = e.Id,
            Identifier = e.Identifier,
            Name = e.Name,
            Type = e.Type,
            Location = e.Location,
            ConsecutiveFailureCount = e.ConsecutiveFailureCount,
            FlagReason = $"Exceeded {_consecutiveFailureThreshold} consecutive inspection failures",
            CalibrationValidUntil = e.CalibrationValidUntil
        });
    }

    public async Task<bool> MarkAsOperationalAsync(Guid equipmentId)
    {
        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == equipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            return false;
        }

        // validate that calibration is still valid before marking operational
        if (equipment.IsCalibrationExpired())
        {
            throw new InvalidOperationException(
                $"Cannot mark equipment {equipment.Identifier} as operational: calibration has expired.");
        }

        equipment.MarkAsOperational();
        await _context.SaveChangesAsync();

        _logger.LogInformation("Marked equipment {Identifier} as operational", equipment.Identifier);

        await _publishEndpoint.Publish(new EquipmentOperational
        {
            EquipmentId = equipment.Id
        });

        await _publishEndpoint.Publish(new EquipmentStatusChanged
        {
            EquipmentId = equipment.Id,
            Identifier = equipment.Identifier,
            Status = equipment.Status,
            CalibrationValidUntil = equipment.CalibrationValidUntil
        });

        return true;
    }

    // inspection result handler

    public async Task HandleInspectionCompletedAsync(Guid equipmentId, bool passed)
    {
        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == equipmentId && !e.IsDecommissioned);

        if (equipment == null)
        {
            _logger.LogWarning("Received inspection result for unknown equipment: {EquipmentId}", equipmentId);
            return;
        }

        var shouldFlag = equipment.RecordInspectionResult(passed, _consecutiveFailureThreshold);
        
        if (shouldFlag && equipment.Status != EquipmentStatus.Flagged)
        {
            equipment.Flag();
            
            _logger.LogWarning(
                "Equipment {Identifier} flagged due to {Count} consecutive failures",
                equipment.Identifier, equipment.ConsecutiveFailureCount);

            await _publishEndpoint.Publish(new EquipmentFlagged
            {
                EquipmentId = equipment.Id,
                Reason = $"Exceeded {_consecutiveFailureThreshold} consecutive inspection failures",
                ConsecutiveFailureCount = equipment.ConsecutiveFailureCount
            });

            await _publishEndpoint.Publish(new EquipmentStatusChanged
            {
                EquipmentId = equipment.Id,
                Identifier = equipment.Identifier,
                Status = equipment.Status,
                CalibrationValidUntil = equipment.CalibrationValidUntil
            });
        }

        await _context.SaveChangesAsync();
    }

    // mapping helpers

    private static EquipmentResponse MapToResponse(Equipment equipment)
    {
        return new EquipmentResponse
        {
            Id = equipment.Id,
            Identifier = equipment.Identifier,
            Name = equipment.Name,
            Type = equipment.Type,
            Location = equipment.Location,
            Status = equipment.Status,
            ConsecutiveFailureCount = equipment.ConsecutiveFailureCount,
            CalibrationValidUntil = equipment.CalibrationValidUntil,
            IsCalibrationValid = equipment.CalibrationValidUntil.HasValue && 
                                 equipment.CalibrationValidUntil.Value > DateTime.UtcNow,
            CreatedAt = equipment.CreatedAt,
            UpdatedAt = equipment.UpdatedAt
        };
    }

    private static EquipmentDetailResponse MapToDetailResponse(Equipment equipment)
    {
        return new EquipmentDetailResponse
        {
            Id = equipment.Id,
            Identifier = equipment.Identifier,
            Name = equipment.Name,
            Type = equipment.Type,
            Location = equipment.Location,
            Status = equipment.Status,
            ConsecutiveFailureCount = equipment.ConsecutiveFailureCount,
            CalibrationValidUntil = equipment.CalibrationValidUntil,
            IsCalibrationValid = equipment.CalibrationValidUntil.HasValue && 
                                 equipment.CalibrationValidUntil.Value > DateTime.UtcNow,
            CreatedAt = equipment.CreatedAt,
            UpdatedAt = equipment.UpdatedAt,
            CalibrationRecords = equipment.CalibrationRecords.Select(MapToCalibrationResponse),
            MaintenanceEvents = equipment.MaintenanceEvents.Select(MapToMaintenanceResponse)
        };
    }

    private static CalibrationRecordResponse MapToCalibrationResponse(CalibrationRecord record)
    {
        return new CalibrationRecordResponse
        {
            Id = record.Id,
            EquipmentId = record.EquipmentId,
            CalibratedAt = record.CalibratedAt,
            CalibratedBy = record.CalibratedBy,
            ValidUntil = record.ValidUntil,
            CertificateReference = record.CertificateReference,
            Notes = record.Notes,
            CreatedAt = record.CreatedAt
        };
    }

    private static MaintenanceEventResponse MapToMaintenanceResponse(MaintenanceEvent maintenanceEvent)
    {
        return new MaintenanceEventResponse
        {
            Id = maintenanceEvent.Id,
            EquipmentId = maintenanceEvent.EquipmentId,
            Type = maintenanceEvent.Type,
            StartedAt = maintenanceEvent.StartedAt,
            CompletedAt = maintenanceEvent.CompletedAt,
            PerformedBy = maintenanceEvent.PerformedBy,
            Description = maintenanceEvent.Description,
            Notes = maintenanceEvent.Notes,
            CreatedAt = maintenanceEvent.CreatedAt
        };
    }
}