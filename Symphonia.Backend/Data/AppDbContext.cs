using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Symphonia.Backend.Models;

namespace Symphonia.Backend.Data;

/// <summary>Maps backend entities to the MySQL schema maintained in the SQL folder.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Score> Scores => Set<Score>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Network byte order matches MySQL UUID_TO_BIN(uuid) and keeps the v7 timestamp first.
        var uuid = new ValueConverter<Guid, byte[]>(
            id => id.ToByteArray(true),
            bytes => new Guid(bytes, true));
        modelBuilder.Entity<User>().Property(user => user.Id).HasConversion(uuid);

        var stats = modelBuilder.Entity<SongStatistics>();
        stats.HasKey(s => new { s.UserId, s.SongId });
        stats.Property(s => s.UserId).HasConversion(uuid);

        var utc = new ValueConverter<DateTime, DateTime>(
            time => time, time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
        stats.Property(s => s.FirstPlayed).HasConversion(utc);
        stats.Property(s => s.LastPlayed).HasConversion(utc);

        var scores = modelBuilder.Entity<Score>();
        scores.Property(s => s.Id).HasConversion(uuid);
        scores.Property(s => s.UserId).HasConversion(uuid);
        scores.HasOne<User>().WithMany().HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // MySQL DATETIME does not carry a time zone. Restore UTC on reads.
        scores.Property(s => s.PlayedAt).HasConversion(utc);
    }
}
