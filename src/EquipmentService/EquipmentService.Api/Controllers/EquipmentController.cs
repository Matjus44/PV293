using Microsoft.AspNetCore.Mvc;
using EquipmentService.Api.DTOs.Requests;
using EquipmentService.Api.DTOs.Responses;
using EquipmentService.Api.Services;

namespace EquipmentService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EquipmentController : ControllerBase
{
    private readonly IEquipmentService _equipmentService;
    private readonly ILogger<EquipmentController> _logger;

    public EquipmentController(IEquipmentService equipmentService, ILogger<EquipmentController> logger)
    {
        _equipmentService = equipmentService;
        _logger = logger;
    }

    /// <summary>
    /// Get all equipment
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EquipmentResponse>>> GetAll(
        [FromQuery] bool includeDecommissioned = false)
    {
        var equipment = await _equipmentService.GetAllEquipmentAsync(includeDecommissioned);
        return Ok(equipment);
    }

    /// <summary>
    /// Get equipment by ID with calibration and maintenance history
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EquipmentDetailResponse>> GetById(Guid id)
    {
        var equipment = await _equipmentService.GetEquipmentDetailByIdAsync(id);
        
        if (equipment == null)
        {
            return NotFound(new { message = $"Equipment with ID {id} not found." });
        }

        return Ok(equipment);
    }

    /// <summary>
    /// Register new equipment
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<EquipmentResponse>> Register([FromBody] RegisterEquipmentRequest request)
    {
        try
        {
            var equipment = await _equipmentService.RegisterEquipmentAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = equipment.Id }, equipment);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Update equipment details
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EquipmentResponse>> Update(Guid id, [FromBody] UpdateEquipmentRequest request)
    {
        try
        {
            var equipment = await _equipmentService.UpdateEquipmentAsync(id, request);
            
            if (equipment == null)
            {
                return NotFound(new { message = $"Equipment with ID {id} not found." });
            }

            return Ok(equipment);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Decommission equipment (soft delete)
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Decommission(Guid id)
    {
        var result = await _equipmentService.DecommissionEquipmentAsync(id);
        
        if (!result)
        {
            return NotFound(new { message = $"Equipment with ID {id} not found." });
        }

        return NoContent();
    }

    /// <summary>
    /// Get all flagged equipment
    /// </summary>
    [HttpGet("flagged")]
    public async Task<ActionResult<IEnumerable<FlaggedEquipmentResponse>>> GetFlagged()
    {
        var flaggedEquipment = await _equipmentService.GetFlaggedEquipmentAsync();
        return Ok(flaggedEquipment);
    }

    /// <summary>
    /// Mark equipment as operational (after maintenance/repair)
    /// </summary>
    [HttpPost("{id:guid}/mark-operational")]
    public async Task<ActionResult> MarkAsOperational(Guid id)
    {
        try
        {
            var result = await _equipmentService.MarkAsOperationalAsync(id);
            
            if (!result)
            {
                return NotFound(new { message = $"Equipment with ID {id} not found." });
            }

            return Ok(new { message = "Equipment marked as operational." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}