using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XYZEventsAPI.Data;

namespace XYZEventsAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin,Organiser")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db) => _db = db;

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role);

        var eventsQuery = _db.Events
            .Include(e => e.Bookings)
            .ThenInclude(b => b.User)
            .AsQueryable();

        if (role != "SuperAdmin")
            eventsQuery = eventsQuery.Where(e => e.OrganiserId == userId);

        var events = await eventsQuery.ToListAsync();

        var eventStats = events.Select(e =>
        {
            var confirmed = e.Bookings.Where(b => b.Status == "Confirmed").ToList();
            return new
            {
                e.Id,
                e.Title,
                e.Status,
                e.Capacity,
                ConfirmedBookings = confirmed.Count,
                RemainingSeats = e.Capacity - confirmed.Count,
                OccupancyPercent = e.Capacity > 0 ? Math.Round((double)confirmed.Count / e.Capacity * 100, 1) : 0,
                Participants = confirmed.Select(b => new { b.User!.FullName, b.User.Email, b.BookedAt })
            };
        }).ToList();

        return Ok(new
        {
            TotalEvents = events.Count,
            PublishedEvents = events.Count(e => e.Status == "Published"),
            TotalConfirmedBookings = eventStats.Sum(x => x.ConfirmedBookings),
            TotalCapacity = eventStats.Sum(x => x.Capacity),
            Events = eventStats
        });
    }
}