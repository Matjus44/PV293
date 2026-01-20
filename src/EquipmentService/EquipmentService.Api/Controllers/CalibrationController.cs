using Microsoft.AspNetCore.Mvc;
using EquipmentService.Api.DTOs.Requests;
using EquipmentService.Api.DTOs.Responses;
using EquipmentService.Api.Services;

namespace EquipmentService.Api.Controllers;

[ApiController]
[Route("api/equipment/{equipmentId:guid}/calibration")]
public class CalibrationController : ControllerBase
{
    private readonly IEquipmentService _equipmentService;
    private readonly ILogger<CalibrationController> _logger;

    public CalibrationController(IEquipmentService equipmentService, ILogger<CalibrationController> logger)
    {
        _equipmentService = equipmentService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<CalibrationRecordResponse>> RecordCalibration(
        Guid equipmentId,
        [FromBody] RecordCalibrationRequest request)
    {
        var calibration = await _equipmentService.RecordCalibrationAsync(equipmentId, request);
        
        if (calibration == null)
        {
            return NotFound(new { message = $"Equipment with ID {equipmentId} not found." });
        }

        return CreatedAtAction(
            actionName: "GetById",
            controllerName: "Equipment",
            routeValues: new { id = equipmentId },
            value: calibration);
    }
}