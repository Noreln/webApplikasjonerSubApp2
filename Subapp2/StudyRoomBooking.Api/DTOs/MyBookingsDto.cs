namespace StudyRoomBooking.Api.DTOs;
/// <summary> Data for My Bookings page: the search name and the matching bookings </summary>
public class MyBookingsDto
{
public string? Name { get; set; }
public List<BookingListItemDto> Bookings { get; set; } = [];
}