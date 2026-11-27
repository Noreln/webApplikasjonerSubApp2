using System.ComponentModel.DataAnnotations;

namespace StudyRoomBooking.Api.Models;

public class Equipment
{
    public int Id { get; set; }
    [Required]
    public string Name {get; set;} = string.Empty;
    //navigation property
    public ICollection<Room> Rooms { get; set; } = [];
}