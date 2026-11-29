using Microsoft.AspNetCore.Mvc;
using StudyRoomBooking.Api.Models;
using StudyRoomBooking.Api.Repositories;
using StudyRoomBooking.Api.DTOs;

namespace StudyRoomBooking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EquipmentController : ControllerBase
{
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly ILogger<EquipmentController> _logger;

    public EquipmentController(IEquipmentRepository equipmentRepository,
    ILogger<EquipmentController> logger)
    {
        _equipmentRepository = equipmentRepository;
        _logger = logger;
    }
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            List<Equipment> equipment = await _equipmentRepository.GetAllAsync();

            var model = equipment
            .Select(e => new EquipmentListItemDto
            {
                Id = e.Id,
                Name = e.Name,
                RoomCount = e.Rooms.Count
            })
            .ToList();

            return Ok(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load the equipment list.");
            return Problem("Could not load the equipment list.", statusCode: 500);
        }
    }
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            Equipment? equipment = await _equipmentRepository.GetByIdAsync(id);
            if (equipment == null)
            {
                return NotFound();
            }
            var model = new EquipmentListItemDto
            {
                Id = equipment.Id,
                Name = equipment.Name,
                RoomCount = equipment.Rooms.Count
            };
            return Ok(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load equipment {EquipmentId} for editing", id);
            return Problem("Could not load the equipment", statusCode: 500);
        }
    }
    [HttpPost]
    public async Task<IActionResult> Create(EquipmentFormDto model)
    {
        try
        {
            if (await _equipmentRepository.NameExistsAsync(model.Name))
            {
                ModelState.AddModelError(nameof(model.Name), "Equipment with this name already exists.");
                return Conflict(new ValidationProblemDetails(ModelState) { Status = 409 });
            }
            var equipment = new Equipment { Name = model.Name.Trim() };
            await _equipmentRepository.CreateAsync(equipment);

            _logger.LogInformation("Equipment {EquipmentId} ({Name}) created.", equipment.Id, equipment.Name);
            return CreatedAtAction(nameof(Details), new { id = equipment.Id }, new EquipmentListItemDto
            {
                Id = equipment.Id,
                Name = equipment.Name,
                RoomCount = 0
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create equipment {Name}.", model.Name);
            return Problem("Something went wrong while saving. Please try again.", statusCode: 500);
        }
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Edit(int id, EquipmentFormDto model)
    {
        try
        {
            Equipment? equipment = await _equipmentRepository.GetByIdAsync(id);
            if (equipment == null)
            {
                return NotFound();
            }
            if (await _equipmentRepository.NameExistsAsync(model.Name, id))
            {
                ModelState.AddModelError(nameof(model.Name), "Equipment with this name already exists.");
                return Conflict(new ValidationProblemDetails(ModelState) { Status = 409 });
            }
            equipment.Name = model.Name.Trim();
            await _equipmentRepository.UpdateAsync(equipment);

            _logger.LogInformation("Equipment {EquipmentId} renamed to {Name}", equipment.Id, equipment.Name);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update equipment {EquipmentId}.", id);
            return Problem("Something went wrong while saving. Please try again.", statusCode: 500);
        }
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            Equipment? equipment = await _equipmentRepository.GetByIdAsync(id);
            if (equipment == null)
            {
                return NotFound();
            }
            if (await _equipmentRepository.IsInUseAsync(id))
            {
                _logger.LogWarning("Blocked deletion of equipment {EquipmentId} because it is in use.", id);
                return Conflict(new ProblemDetails
                {
                    Status = 409,
                    Detail = "This equipment is used by one or more rooms. Remove it from those rooms first"
                });
            }
            await _equipmentRepository.DeleteAsync(equipment);
            _logger.LogInformation("Equipment {EquipmentId} ({Name}) deleted.", equipment.Id, equipment.Name);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete equipment {EquipmentId}.", id);
            return Problem("Could not delete this equipment", statusCode: 500);
        }
    }
}


