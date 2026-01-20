using EquipmentService.Api.Domain.Entities;
using EquipmentService.Api.DTOs.Requests;
using EquipmentService.Api.DTOs.Responses;

namespace EquipmentService.Api.Services;

public interface IEquipmentService
{
    Task<EquipmentResponse> RegisterEquipmentAsync(RegisterEquipmentRequest request);
    Task<EquipmentResponse?> GetEquipmentByIdAsync(Guid id);
    Task<EquipmentDetailResponse?> GetEquipmentDetailByIdAsync(Guid id);
    Task<IEnumerable<EquipmentResponse>> GetAllEquipmentAsync(bool includeDecommissioned = false);
    Task<EquipmentResponse?> UpdateEquipmentAsync(Guid id, UpdateEquipmentRequest request);
    Task<bool> DecommissionEquipmentAsync(Guid id);
    
    Task<CalibrationRecordResponse?> RecordCalibrationAsync(Guid equipmentId, RecordCalibrationRequest request);
    
    Task<MaintenanceEventResponse?> StartMaintenanceAsync(Guid equipmentId, StartMaintenanceRequest request);
    Task<MaintenanceEventResponse?> CompleteMaintenanceAsync(Guid equipmentId, CompleteMaintenanceRequest request);
    
    Task<IEnumerable<FlaggedEquipmentResponse>> GetFlaggedEquipmentAsync();
    Task<bool> MarkAsOperationalAsync(Guid equipmentId);
    
    Task HandleInspectionCompletedAsync(Guid equipmentId, bool passed);
}