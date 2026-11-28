using System.ComponentModel.DataAnnotations;

namespace StudyRoomBooking.Api.DTOs;

public class EquipmentFormDto
{
  [Required(ErrorMessage = "Please enter a name")]
  [StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
  public string Name { get; set; } = string.Empty;
}