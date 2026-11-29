using Microsoft.AspNetCore.Mvc;
using StudyRoomBooking.Api.Models;
using StudyRoomBooking.Api.Repositories;
using StudyRoomBooking.Api.Services;
using StudyRoomBooking.Api.DTOs;

namespace StudyRoomBooking.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingController : ControllerBase
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IBookingService _bookingService;
    private readonly IRoomRepository _roomRepository;
    private readonly ILogger<BookingController> _logger;

    public BookingController(
      IRoomRepository roomRepository,
      IBookingRepository bookingRepository,
      IBookingService bookingService,
      ILogger<BookingController> logger)
    {
        _roomRepository = roomRepository;
        _bookingRepository = bookingRepository;
        _bookingService = bookingService;
        _logger = logger;
    }
    [HttpGet("mine")]
    public async Task<IActionResult> MyBookings([FromQuery] string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new ProblemDetails { Status = 400, Detail = "Please enter your name" });
        }
        try
        {
            var bookings = await _bookingRepository.GetByBookedByAsync(name.Trim());
            var model = bookings
            .Select(b => new BookingListItemDto
            {
                Id = b.Id,
                RoomName = b.Room?.Name ?? "Unknown room",
                RoomLocation = b.Room?.Location ?? "Unknown location",
                Date = b.Date,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                People = b.People
            })
            .ToList();

            return Ok(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load bookings for {Name}. ", name);
            return Problem("Could not load your bookings. Please try again", statusCode: 500);
        }
    }
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            Booking? booking = await _bookingRepository.GetByIdAsync(id);
            if (booking == null)
            {
                return NotFound();
            }
            var model = new BookingFormDto
            {
                Id = booking.Id,
                RoomId = booking.RoomId,
                BookedBy = booking.BookedBy,
                Date = booking.Date,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                People = booking.People
            };

            return Ok(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load booking {BookingId} for editing.", id);
            return Problem("Could not load the booking", statusCode: 500);
        }
    }
    /// <summary>
    /// Creates a new booking after checking input and domain rules.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create(BookingFormDto model)
    {
        try
        {
            Room? room = await _roomRepository.GetByIdAsync(model.RoomId);
            if (room == null)
            {
                return NotFound();
            }
            var booking = new Booking
            {
                RoomId = model.RoomId,
                BookedBy = model.BookedBy.Trim(),
                Date = model.Date,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                People = model.People
            };
            // Domain rules (overlap + capacity) are checked in BookingService
            var ruleErrors = await _bookingService.ValidateBookingAsync(booking, room);
            foreach (var error in ruleErrors)
            {
                ModelState.AddModelError(error.Field, error.Message);
            }
            if (!ModelState.IsValid)
            {
                return Conflict(new ValidationProblemDetails(ModelState) { Status = 409 });
            }
            await _bookingRepository.AddAsync(booking);
            _logger.LogInformation("Booking created for room {RoomId} by {BookedBy}.", booking.RoomId, booking.BookedBy);

            return CreatedAtAction(nameof(Details), new { id = booking.Id }, new BookingListItemDto
            {
                Id = booking.Id,
                RoomId = booking.RoomId,
                RoomName = room.Name,
                RoomLocation = room.Location,
                Date = booking.Date,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                People = booking.People,
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save booking for room {RoomId}.", model.RoomId);
            return Problem("Something went wrong while saving your booking. Please try again.", statusCode: 500);
        }
    }
    /// <summary>
    /// Saves changes to an existing booking after checking the domain rules.
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Edit(int id, BookingFormDto model)
    {
        try
        {
            Booking? booking = await _bookingRepository.GetByIdAsync(id);
            if (booking == null)
            {
                return NotFound();
            }
            // Use the booking's real room, not the roomId posted from the form
            Room? room = await _roomRepository.GetByIdAsync(booking.RoomId);
            if (room == null)
            {
                return NotFound();
            }
            // Update the tracked booking instead of creating a new one
            booking.BookedBy = model.BookedBy.Trim();
            booking.Date = model.Date;
            booking.StartTime = model.StartTime;
            booking.EndTime = model.EndTime;
            booking.People = model.People;

            //  exclude this booking from the overlap check
            var ruleErrors = await _bookingService.ValidateBookingAsync(booking, room, booking.Id);
            foreach (var error in ruleErrors)
            {
                ModelState.AddModelError(error.Field, error.Message);
            }
            // Show the form again if a domain rule was broken
            if (!ModelState.IsValid)
            {
                return Conflict(new ValidationProblemDetails(ModelState) { Status = 409 });
            }
            await _bookingRepository.UpdateAsync(booking);
            _logger.LogInformation("Booking {BookingId} updated by {BookedBy}.", booking.Id, booking.BookedBy);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save booking {BookingId}.", id);
            return Problem("Something went wrong while saving your changes. Please try again.", statusCode: 500);

        }
    }
    /// <summary>
    ///  Shows a confirmation page before a booking is cancelled.
    /// </summary>/// 
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            Booking? booking = await _bookingRepository.GetByIdAsync(id);
            if (booking == null)
            {
                return NotFound();
            }
            //Remember the name before deleting, so we can go back to the user's list.
            string bookedBy = booking.BookedBy;

            await _bookingRepository.DeleteAsync(booking);
            _logger.LogInformation("Booking {BookingId} cancelled by {BookedBy}.", id, bookedBy);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel booking {BookingId}.", id);
            return Problem("Could not cancel the booking", statusCode: 500);
        }
    }
}



