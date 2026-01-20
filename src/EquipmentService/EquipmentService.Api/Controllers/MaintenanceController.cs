using Microsoft.AspNetCore.Mvc;
using EquipmentService.Api.DTOs.Requests;
using EquipmentService.Api.DTOs.Responses;
using EquipmentService.Api.Services;

namespace EquipmentService.Api.Controllers;

[ApiController]
[Route("api/equipment/{equipmentId:guid}/maintenance")]
public class MaintenanceController : ControllerBase
{
    private readonly IEquipmentService _equipmentService;
    private readonly ILogger<MaintenanceController> _logger;

    public MaintenanceController(IEquipmentService equipmentService, ILogger<MaintenanceController> logger)
    {
        _equipmentService = equipmentService;
        _logger = logger;
    }

    [HttpPost("start")]
    public async Task<ActionResult<MaintenanceEventResponse>> StartMaintenance(
        Guid equipmentId,
        [FromBody] StartMaintenanceRequest request)
    {
        try
        {
            var maintenance = await _equipmentService.StartMaintenanceAsync(equipmentId, request);
            
            if (maintenance == null)
            {
                return NotFound(new { message = $"Equipment with ID {equipmentId} not found." });
            }

            return CreatedAtAction(
                actionName: "GetById",
                controllerName: "Equipment",
                routeValues: new { id = equipmentId },
                value: maintenance);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("complete")]
    public async Task<ActionResult<MaintenanceEventResponse>> CompleteMaintenance(
        Guid equipmentId,
        [FromBody] CompleteMaintenanceRequest request)
    {
        try
        {
            var maintenance = await _equipmentService.CompleteMaintenanceAsync(equipmentId, request);
            
            if (maintenance == null)
            {
                return NotFound(new { message = $"Equipment with ID {equipmentId} not found." });
            }

            return Ok(maintenance);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}