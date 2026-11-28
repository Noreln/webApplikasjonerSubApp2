
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyRoomBooking.Api.Models;
using StudyRoomBooking.Api.DTOs;

namespace StudyRoomBooking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomsController : ControllerBase
{
    private readonly RoomDbContext _db;

    public RoomsController(RoomDbContext db)
    {
        _db = db;
    }

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailableRooms(
        [FromQuery] DateTime date,
        [FromQuery] TimeOnly startTime,
        [FromQuery] TimeOnly endTime,
        [FromQuery] int people)
    {
        if (endTime <= startTime)
            return BadRequest("End time must be after start time.");

        var availableRooms = await _db.Rooms
            .Where(room => room.Capacity >= people)
            .Where(room => !_db.Bookings.Any(booking =>
                booking.RoomId == room.Id &&
                booking.Date == date.Date &&
                booking.StartTime < endTime &&
                booking.EndTime > startTime))
            .ToListAsync();

        return Ok(availableRooms);
    }

    [HttpDelete("{id}")]
public async Task<IActionResult> DeleteRoom(int id)
{
    var room = await _db.Rooms
        .FirstOrDefaultAsync(r => r.Id == id);

    if (room == null)
    {
        return NotFound("Room not found.");
    }

    // Prevent deletion if the room has bookings
    bool hasBookings = await _db.Bookings
        .AnyAsync(b => b.RoomId == id);

    if (hasBookings)
    {
        return BadRequest(
            "This room cannot be deleted because it has bookings."
        );
    }

    _db.Rooms.Remove(room);
    await _db.SaveChangesAsync();

    return NoContent();
}

[HttpPost]
public async Task<IActionResult> CreateRoom(CreateRoomRequest request)
{
    var room = new Room
    {
        Name = request.Name,
        Capacity = request.Capacity,
        Location = request.Location,
        Description = request.Description
    };

    _db.Rooms.Add(room);
    await _db.SaveChangesAsync();

    return Ok(room);
}


[HttpPut("{id}")]
public async Task<IActionResult> UpdateRoom(
    int id,
    UpdateRoomRequest request)
{
    var room = await _db.Rooms
        .FirstOrDefaultAsync(r => r.Id == id);

    if (room == null)
    {
        return NotFound("Room not found.");
    }

    // Prevent reducing capacity below the number
    // of people in an existing booking.
    bool hasTooLargeBookings = await _db.Bookings
        .AnyAsync(b =>
            b.RoomId == id &&
            b.People > request.Capacity);

    if (hasTooLargeBookings)
    {
        return BadRequest(
            "Capacity cannot be lower than the number of people in an existing booking."
        );
    }

    room.Name = request.Name;
    room.Capacity = request.Capacity;
    room.Location = request.Location;
    room.Description = request.Description;

    await _db.SaveChangesAsync();

    return Ok(room);
}
}
