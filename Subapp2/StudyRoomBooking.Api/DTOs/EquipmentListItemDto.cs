namespace StudyRoomBooking.Api.DTOs;

public class EquipmentListItemDto
{
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;

  public int RoomCount { get; set; }

  public bool IsInUse => RoomCount > 0;
}