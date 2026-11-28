using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StreetlightReports.Domain;

namespace StreetlightReports.Data;

/// <summary>
/// EF Core's gateway to the database: one class that knows every table and how the
/// C# classes map onto them. Inheriting from IdentityDbContext adds the ASP.NET Core
/// Identity tables (AspNetUsers, AspNetRoles and friends) next to our own.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<FaultReport> FaultReports => Set<FaultReport>();

    public DbSet<StatusChange> StatusChanges => Set<StatusChange>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Configures the Identity tables. It must run before our own configuration.
        base.OnModelCreating(builder);

        builder.Entity<FaultReport>(report =>
        {
            // A CHECK constraint makes the database itself refuse half a pin, even if a bug in
            // the app tried to save one. The SQL is written to work in SQLite and SQL Server.
            report.ToTable("FaultReports", table => table.HasCheckConstraint(
                "CK_FaultReports_PinComplete",
                "(Latitude IS NULL AND Longitude IS NULL) OR (Latitude IS NOT NULL AND Longitude IS NOT NULL)"));

            report.Property(r => r.Reference).HasMaxLength(12);
            report.HasIndex(r => r.Reference).IsUnique();

            report.Property(r => r.StreetName).HasMaxLength(100);
            report.Property(r => r.Landmark).HasMaxLength(150);
            report.Property(r => r.LampPostNumber).HasMaxLength(20);
            report.Property(r => r.Description).HasMaxLength(500);

            // Store enums as readable text ("InProgress") rather than numbers (2).
            report.Property(r => r.FaultType).HasConversion<string>().HasMaxLength(20);

            // IsConcurrencyToken adds "AND Status = <the value we loaded>" to the UPDATE, so if two
            // staff members move the same report at the same moment, the second save fails safely.
            report.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();

            // The staff queue filters by status and sorts newest first, so index both columns together.
            report.HasIndex(r => new { r.Status, r.CreatedAtUtc });

            // One report has many status changes. Deleting a report deletes its history.
            report.HasMany(r => r.StatusChanges)
                .WithOne()
                .HasForeignKey(change => change.FaultReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StatusChange>(change =>
        {
            change.ToTable("StatusChanges");
            change.Property(c => c.FromStatus).HasConversion<string>().HasMaxLength(20);
            change.Property(c => c.ToStatus).HasConversion<string>().HasMaxLength(20);
            change.Property(c => c.ChangedBy).HasMaxLength(256);
            change.Property(c => c.Note).HasMaxLength(500);
            change.HasIndex(c => new { c.FaultReportId, c.ChangedAtUtc });
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite has no date type, and EF reads dates back with Kind = Unspecified.
        // We only ever store UTC, so label them as UTC on the way out.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }
}

/// <summary>Saves DateTime values as UTC and marks them as UTC when they are read back.</summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    toDatabase => toDatabase.Kind == DateTimeKind.Local ? toDatabase.ToUniversalTime() : toDatabase,
    fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc));
