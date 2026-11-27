
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyRoomBooking.Api.Models;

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
}
