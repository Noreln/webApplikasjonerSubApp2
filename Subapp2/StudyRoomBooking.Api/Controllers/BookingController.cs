
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyRoomBooking.Api.Models;
using StudyRoomBooking.Api.Repositories;
using System.Security.Claims;

namespace StudyRoomBooking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingRepository _bookingRepository;
    private readonly RoomDbContext _db;

    public BookingsController(
        IBookingRepository bookingRepository,
        RoomDbContext db)
    {
        _bookingRepository = bookingRepository;
        _db = db;
    }

    // GET: api/bookings/my
    // Retrieve bookings belonging to the logged-in user
    [HttpGet("my")]
    public async Task<IActionResult> GetMyBookings()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId == null)
            return Unauthorized();

        var bookings = await _bookingRepository.GetByUserIdAsync(userId);

        return Ok(bookings);
    }

    // POST: api/bookings
    // Create a booking for the logged-in user
    [HttpPost]
    public async Task<IActionResult> CreateBooking(Booking booking)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId == null)
            return Unauthorized();

        // Check that the room exists
        var room = await _db.Rooms
            .FirstOrDefaultAsync(r => r.Id == booking.RoomId);

        if (room == null)
            return NotFound("Room not found.");

        // Check that the requested number of people fits
        if (booking.People > room.Capacity)
            return BadRequest("The room does not have enough capacity.");

        // Check for overlapping bookings
        var hasConflict = await _db.Bookings.AnyAsync(b =>
            b.RoomId == booking.RoomId &&
            b.Date.Date == booking.Date.Date &&
            b.StartTime < booking.EndTime &&
            b.EndTime > booking.StartTime);

        if (hasConflict)
            return Conflict("The room is already booked during this time.");

        // Set the account ID from the authenticated user.
        // Never trust a UserId sent by the frontend.
        booking.UserId = userId;
        booking.User = null;

        await _bookingRepository.AddAsync(booking);

        return Ok(booking);
    }

    // DELETE: api/bookings/5
    // Cancel only a booking belonging to the logged-in user
    [HttpDelete("{id}")]
    public async Task<IActionResult> CancelBooking(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId == null)
            return Unauthorized();

        var booking = await _db.Bookings
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking == null)
            return NotFound("Booking not found.");

        if (booking.UserId != userId)
            return Forbid();

        await _bookingRepository.DeleteAsync(booking);

        return NoContent();
    }
}
