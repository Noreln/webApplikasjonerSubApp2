
using System.ComponentModel.DataAnnotations;

namespace StudyRoomBooking.Api.DTOs;

public class CreateRoomRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 12, ErrorMessage = "Capacity must be between 1 and 12.")]
    public int Capacity { get; set; }

    [Required]
    [StringLength(50)]
    public string Location { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }
}
