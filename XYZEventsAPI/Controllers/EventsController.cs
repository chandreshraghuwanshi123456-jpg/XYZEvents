using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XYZEventsAPI.Data;
using XYZEventsAPI.Models;

namespace XYZEventsAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _db;

    public EventsController(AppDbContext db) => _db = db;

    // 1. Get all Published events (visible to everyone)
    [HttpGet]
    public async Task<IActionResult> GetPublishedEvents()
    {
        var events = await _db.Events
            .Where(e => e.Status == "Published")
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                e.EventDate,
                e.Location,
                e.Capacity,
                e.Status,
                BookedSeats = e.Bookings.Count(b => b.Status == "Confirmed"),
                RemainingSeats = e.Capacity - e.Bookings.Count(b => b.Status == "Confirmed")
            })
            .ToListAsync();

        return Ok(events);
    }

    // 2. Get all events including Drafts (SuperAdmin sees all; Organiser sees own)
    [HttpGet("manage")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> GetManagedEvents()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role);

        var query = _db.Events.AsQueryable();
        if (role != "SuperAdmin")
            query = query.Where(e => e.OrganiserId == userId);

        var events = await query
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                e.EventDate,
                e.Location,
                e.Capacity,
                e.Status,
                BookedSeats = e.Bookings.Count(b => b.Status == "Confirmed"),
                RemainingSeats = e.Capacity - e.Bookings.Count(b => b.Status == "Confirmed")
            })
            .ToListAsync();

        return Ok(events);
    }

    // 3. Create a new Event
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> CreateEvent(EventDto dto)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var ev = new Event
        {
            Title = dto.Title,
            Description = dto.Description,
            EventDate = dto.EventDate,
            Location = dto.Location,
            Capacity = dto.Capacity,
            Status = "Draft",
            OrganiserId = userId
        };

        _db.Events.Add(ev);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Event created as Draft!", ev.Id, ev.Title, ev.Status });
    }

    // 4. Edit an Event
    [HttpPut("{id}")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> UpdateEvent(int id, EventDto dto)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null) return NotFound(new { message = "Event not found." });

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role);
        if (role != "SuperAdmin" && ev.OrganiserId != userId)
            return Forbid();

        ev.Title = dto.Title;
        ev.Description = dto.Description;
        ev.EventDate = dto.EventDate;
        ev.Location = dto.Location;
        ev.Capacity = dto.Capacity;

        await _db.SaveChangesAsync();
        return Ok(new { message = "Event updated!", ev.Id, ev.Title });
    }

    // 5. Publish an Event
    [HttpPatch("{id}/publish")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> PublishEvent(int id)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null) return NotFound(new { message = "Event not found." });

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role);
        if (role != "SuperAdmin" && ev.OrganiserId != userId)
            return Forbid();

        ev.Status = "Published";
        await _db.SaveChangesAsync();
        return Ok(new { message = $"Event '{ev.Title}' is now Published!" });
    }
}

public record EventDto(string Title, string Description, DateTime EventDate, string Location, int Capacity);