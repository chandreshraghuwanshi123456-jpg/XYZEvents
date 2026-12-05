using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XYZEventsAPI.Data;
using XYZEventsAPI.Models;

namespace XYZEventsAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public BookingsController(AppDbContext db) => _db = db;

    // 1. Register / Book an Event (Prevents duplicates & enforces seat capacity)
    [HttpPost]
    public async Task<IActionResult> BookEvent(BookDto dto)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var ev = await _db.Events
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == dto.EventId);

        if (ev == null || ev.Status != "Published")
            return NotFound(new { message = "Published event not found." });

        // Prevent duplicate registration
        bool alreadyBooked = ev.Bookings.Any(b => b.UserId == userId && b.Status == "Confirmed");
        if (alreadyBooked)
            return BadRequest(new { message = "You are already registered for this event." });

        // Enforce seat/capacity control
        int confirmedCount = ev.Bookings.Count(b => b.Status == "Confirmed");
        if (confirmedCount >= ev.Capacity)
            return BadRequest(new { message = "Event is full. No seats remaining." });

        var booking = new Booking
        {
            UserId = userId,
            EventId = ev.Id,
            Status = "Confirmed"
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Booking confirmed!", booking.Id, EventTitle = ev.Title });
    }

    // 2. Cancel a Booking
    [HttpPatch("{id}/cancel")]
    public async Task<IActionResult> CancelBooking(int id)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role);

        var booking = await _db.Bookings.FindAsync(id);
        if (booking == null) return NotFound(new { message = "Booking not found." });

        if (role != "SuperAdmin" && booking.UserId != userId)
            return Forbid();

        booking.Status = "Cancelled";
        await _db.SaveChangesAsync();

        return Ok(new { message = "Booking cancelled. Seat has been freed." });
    }

    // 3. View My Booking History
    [HttpGet("my-history")]
    public async Task<IActionResult> MyHistory()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var history = await _db.Bookings
            .Where(b => b.UserId == userId)
            .Include(b => b.Event)
            .OrderByDescending(b => b.BookedAt)
            .Select(b => new
            {
                BookingId = b.Id,
                b.EventId,
                EventTitle = b.Event!.Title,
                b.Event.EventDate,
                b.Event.Location,
                b.Status,
                b.BookedAt
            })
            .ToListAsync();

        return Ok(history);
    }
}

public record BookDto(int EventId);