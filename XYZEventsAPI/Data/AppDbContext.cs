using Microsoft.EntityFrameworkCore;
using XYZEventsAPI.Models;

namespace XYZEventsAPI.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Prevent duplicate emails
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();
    }

    // Automatically creates a default SuperAdmin account on first run
    public static void SeedAdmin(AppDbContext db)
    {
        if (!db.Users.Any(u => u.Role == "SuperAdmin"))
        {
            db.Users.Add(new User
            {
                FullName = "System Super Admin",
                Email = "admin@xyzevents.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Role = "SuperAdmin"
            });
            db.SaveChanges();
        }
    }
}