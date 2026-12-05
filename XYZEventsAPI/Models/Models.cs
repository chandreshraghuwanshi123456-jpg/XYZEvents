using System.ComponentModel.DataAnnotations;

namespace XYZEventsAPI.Models;

public class User
{
    public int Id { get; set; }
    [Required] public string FullName { get; set; } = string.Empty;
    [Required] public string Email { get; set; } = string.Empty;
    [Required] public string PasswordHash { get; set; } = string.Empty;
    // Roles: "SuperAdmin", "Organiser", "Participant"
    [Required] public string Role { get; set; } = "Participant";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Event
{
    public int Id { get; set; }
    [Required] public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string Location { get; set; } = string.Empty;
    public int Capacity { get; set; }
    // Status: "Draft", "Published", "Cancelled"
    public string Status { get; set; } = "Draft";
    public int OrganiserId { get; set; }
    public User? Organiser { get; set; }
    public List<Booking> Bookings { get; set; } = new();
}

public class Booking
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int EventId { get; set; }
    public Event? Event { get; set; }
    // Status: "Confirmed", "Cancelled"
    public string Status { get; set; } = "Confirmed";
    public DateTime BookedAt { get; set; } = DateTime.UtcNow;
}