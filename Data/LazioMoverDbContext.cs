using LazioMover.Models;
using Microsoft.EntityFrameworkCore;

namespace LazioMover.Data;

public class LazioMoverDbContext : DbContext
{
    public LazioMoverDbContext(DbContextOptions<LazioMoverDbContext> options)
        : base(options)
    {
    }

    public DbSet<Stop> Stops => Set<Stop>();
    public DbSet<TransitRoute> Routes => Set<TransitRoute>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<NetworkAlert> Alerts => Set<NetworkAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Stop>(entity =>
        {
            entity.ToTable("Stops");
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => s.Name);
            entity.HasIndex(s => new { s.Latitude, s.Longitude });
        });

        modelBuilder.Entity<TransitRoute>(entity =>
        {
            entity.ToTable("Routes");
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => r.Code).IsUnique();
        });

        modelBuilder.Entity<Trip>(entity =>
        {
            entity.ToTable("Trips");
            entity.HasKey(t => t.Id);
            entity.HasIndex(t => new { t.DepartureStopId, t.ArrivalStopId, t.DepartureTime });

            entity.HasOne(t => t.Route)
                .WithMany()
                .HasForeignKey(t => t.RouteId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(t => t.DepartureStop)
                .WithMany()
                .HasForeignKey(t => t.DepartureStopId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.ArrivalStop)
                .WithMany()
                .HasForeignKey(t => t.ArrivalStopId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NetworkAlert>(entity =>
        {
            entity.ToTable("Alerts");
            entity.HasKey(a => a.Id);
        });
    }
}

