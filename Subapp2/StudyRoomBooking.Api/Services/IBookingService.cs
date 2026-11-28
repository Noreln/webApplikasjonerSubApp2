using StudyRoomBooking.Api.DTOs;
using StudyRoomBooking.Api.Models;

namespace StudyRoomBooking.Api.Services;

public interface IBookingService
{
    Task<List<AvailableRoomDto>> SearchRooms(DateTime date, TimeOnly startTime, TimeOnly endTime, int people);
    Task<List<BookingRuleError>> ValidateBookingAsync(Booking booking, Room room, int? excludeBookingId = null);
}