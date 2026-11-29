
using Microsoft.AspNetCore.Mvc;
using StudyRoomBooking.Api.Models;
using StudyRoomBooking.Api.Repositories;
using StudyRoomBooking.Api.Services;
using StudyRoomBooking.Api.DTOs;


namespace StudyRoomBooking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomController : ControllerBase
{
    private readonly IRoomRepository _roomRepository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly ILogger<RoomController> _logger;
    private readonly IBookingRepository _bookingRepository;
    private readonly IBookingService _bookingService;


    public RoomController(
      IRoomRepository roomRepository,
      IEquipmentRepository equipmentRepository,
      IBookingRepository bookingRepository,
      IBookingService bookingService,
      ILogger<RoomController> logger)
    {
        _roomRepository = roomRepository;
        _equipmentRepository = equipmentRepository;
        _bookingRepository = bookingRepository;
        _bookingService = bookingService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<RoomListItemDto>>> Index()
    {
        try
        {
            List<Room> rooms = await _roomRepository.GetAllAsync();

            var model = rooms
            .Select(r => new RoomListItemDto
            {
                Id = r.Id,
                Name = r.Name,
                Location = r.Location,
                Description = r.Description,
                Capacity = r.Capacity,
                EquipmentNames = r.Equipments.Select(e => e.Name).OrderBy(n => n).ToList()
            })
        .ToList();

            return Ok(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load the room list.");
            return Problem("Could not load the room list.",statusCode: 500);
        }
    }
    [HttpGet("available")]
    public async Task<IActionResult> Available([FromQuery] RoomSearchDto model)
    {
        try
        {
            List<AvailableRoomDto> rooms = await _bookingService.SearchRooms(model.Date, model.StartTime, model.EndTime, model.People);
            _logger.LogInformation("Room search for {Date:yyyy-MM-dd} {StartTime}-{EndTime}, {People} people: {Count} rooms found.",
            model.Date, model.StartTime, model.EndTime, model.People, rooms.Count);
            return Ok(rooms);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Room search failed for {Date:yyyy-MM-dd} {StartTime}-{EndTime}.",
            model.Date, model.StartTime, model.EndTime);
            return Problem("Something went wrong while searching for rooms. Please try again.", statusCode: 500);
        }
    }
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            Room? room = await _roomRepository.GetByIdWithEquipmentAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            var model = new RoomFormDto
            {
                Id = room.Id,
                Name = room.Name,
                Capacity = room.Capacity,
                Location = room.Location,
                Description = room.Description,
                //Tick the boxes for the equipment the room already has
                SelectedEquipmentIds = room.Equipments.Select(e => e.Id).ToList()
            };
            return Ok(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load room {RoomId} for editing.", id);
            return Problem("Could not load the room", statusCode: 500);
        }
    }
    [HttpPost]
    public async Task<IActionResult> Create(RoomFormDto model)
    {
        try
        {
            List<Equipment> selectedEquipment = await _equipmentRepository.GetByIdsAsync(model.SelectedEquipmentIds);

            var room = new Room
            {
                Name = model.Name.Trim(),
                Capacity = model.Capacity,
                Location = model.Location.Trim(),
                Description = model.Description?.Trim(),
                Equipments = selectedEquipment
            };
            await _roomRepository.AddAsync(room);
            _logger.LogInformation("Room {RoomId} ({Name}) created with {EquipmentCount} equipment.",
           room.Id, room.Name, selectedEquipment.Count);
            return CreatedAtAction(nameof(Details), new { id = room.Id }, new RoomListItemDto
            {
                Id = room.Id,
                Name = room.Name,
                Location = room.Location,
                Description = room.Description,
                Capacity = room.Capacity,
                EquipmentNames = room.Equipments.Select(e => e.Name).OrderBy(n => n).ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create room {Name}.", model.Name);
            return Problem("Something went wrong while saving the room. Please try again.", statusCode: 500);
        }
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Edit(int id, RoomFormDto model)
    {
        try
        {
            Room? room = await _roomRepository.GetByIdWithEquipmentAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            room.Name = model.Name.Trim();
            room.Capacity = model.Capacity;
            room.Location = model.Location.Trim();
            room.Description = model.Description?.Trim();

            List<Equipment> removed = room.Equipments
            .Where(e => !model.SelectedEquipmentIds.Contains(e.Id))
            .ToList();
            foreach (Equipment equipment in removed)
            {
                room.Equipments.Remove(equipment);
            }

            List<int> currentIds = room.Equipments.Select(e => e.Id).ToList();
            List<Equipment> added = await _equipmentRepository.GetByIdsAsync(
              model.SelectedEquipmentIds.Except(currentIds));
            foreach (Equipment equipment in added)
            {
                room.Equipments.Add(equipment);
            }
            await _roomRepository.UpdateAsync(room);
            _logger.LogInformation("Room {RoomId} updated: {AddedCount} equipment added, {RemovedCount} removed.",
            room.Id, added.Count, removed.Count);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update room {RoomId}.", id);
            return Problem("Something went wrong while saving the room. Please try again.", statusCode: 500);

        }
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            Room? room = await _roomRepository.GetByIdAsync(id);
            if (room == null)
            {
                return NotFound();
            }
            int upcomingCount = await _bookingRepository.CountUpcomingByRoomAsync(id);
            if (upcomingCount > 0)
            {
                _logger.LogWarning("Blocked deletion of room {RoomId} because it has {Count} upcoming bookings.",
                id, upcomingCount);
                return Conflict(new ProblemDetails
                {
                    Status = 409,
                    Detail = $"This room has {upcomingCount} upcoming booking(s) and can't be deleted."
                });
            }
            await _roomRepository.DeleteAsync(room);
            _logger.LogInformation("Room {RoomId} ({Name}) deleted.", room.Id, room.Name);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete room {RoomId}.", id);
            return Problem("Could not delete the room", statusCode: 500);
        }
    }
}


