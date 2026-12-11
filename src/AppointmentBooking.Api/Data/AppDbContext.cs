using AppointmentBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(e =>
        {
            e.Property(x => x.CustomerName).HasMaxLength(100).IsRequired();
            e.Property(x => x.CustomerEmail).HasMaxLength(200).IsRequired();
            e.Property(x => x.ServiceType).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

            // Supports the overlap check and the list endpoint ordering.
            e.HasIndex(x => new { x.ServiceType, x.StartsAtUtc });
            e.HasIndex(x => x.Status);
        });
    }
}
