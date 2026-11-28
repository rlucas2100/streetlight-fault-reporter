using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StreetlightReports.Domain;
using StreetlightReports.Infrastructure;

namespace StreetlightReports.Data;

/// <summary>
/// Creates the Staff role, an optional demo staff account and a set of fictional reports.
/// Laravel equivalent: a DatabaseSeeder.
/// </summary>
public sealed class DemoDataSeeder(
    AppDbContext db,
    UserManager<IdentityUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IConfiguration configuration,
    TimeProvider clock,
    ILogger<DemoDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureStaffRoleAsync();
        await EnsureDemoStaffAccountAsync();

        if (configuration.GetValue("DemoData:SeedReports", defaultValue: false)
            && !await db.FaultReports.AnyAsync(cancellationToken))
        {
            db.FaultReports.AddRange(BuildDemoReports(clock.GetUtcNow().UtcDateTime));
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Added {Count} fictional demo reports", DemoReports.Length);
        }
    }

    private async Task EnsureStaffRoleAsync()
    {
        if (!await roleManager.RoleExistsAsync(StaffAccess.Role))
        {
            await roleManager.CreateAsync(new IdentityRole(StaffAccess.Role));
        }
    }

    /// <summary>
    /// The password never lives in the repository: it comes from User Secrets on a developer's
    /// machine, or from an environment variable (DemoStaff__Password) on a server.
    /// </summary>
    private async Task EnsureDemoStaffAccountAsync()
    {
        var email = configuration["DemoStaff:Email"];
        var password = configuration["DemoStaff:Password"];

        if (string.IsNullOrWhiteSpace(email) || await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "No staff account was created because DemoStaff:Password is not set. Run: " +
                "dotnet user-secrets set \"DemoStaff:Password\" \"<a long passphrase>\" --project src/StreetlightReports");
            return;
        }

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError(
                "Could not create the demo staff account: {Errors}",
                string.Join(" ", result.Errors.Select(error => error.Description)));
            return;
        }

        await userManager.AddToRoleAsync(user, StaffAccess.Role);
        logger.LogInformation("Created the demo staff account {Email}", email);
    }

    private static List<FaultReport> BuildDemoReports(DateTime nowUtc)
    {
        string[] staff = ["j.okafor@example.org", "m.ellis@example.org", "s.chen@example.org"];
        var usedReferences = new HashSet<string>();
        var reports = new List<FaultReport>();

        for (var i = 0; i < DemoReports.Length; i++)
        {
            var demo = DemoReports[i];
            string reference;
            do
            {
                reference = ReferenceGenerator.Create();
            }
            while (!usedReferences.Add(reference));

            var createdAt = nowUtc.AddDays(-demo.DaysAgo);
            var report = FaultReport.Submit(
                reference, demo.Street, demo.Landmark, demo.LampPost, demo.Fault, demo.Description, demo.Pin, createdAt);

            if (demo.FinalStatus >= ReportStatus.InProgress)
            {
                var progressAt = createdAt.AddDays(Math.Min(0.6, demo.DaysAgo * 0.4));
                report.MoveTo(ReportStatus.InProgress, staff[i % staff.Length], demo.ProgressNote, progressAt);
            }

            if (demo.FinalStatus == ReportStatus.Resolved)
            {
                var resolvedAt = createdAt.AddDays(Math.Min(2.5, demo.DaysAgo * 0.8));
                report.MoveTo(ReportStatus.Resolved, staff[(i + 1) % staff.Length], demo.ResolvedNote, resolvedAt);
            }

            reports.Add(report);
        }

        return reports;
    }

    private static MapPin At(double latitude, double longitude) => new(latitude, longitude);

    private sealed record DemoReport(
        string Street,
        string Landmark,
        string? LampPost,
        FaultType Fault,
        string? Description,
        double DaysAgo,
        ReportStatus FinalStatus,
        MapPin? Pin,
        string? ProgressNote = null,
        string? ResolvedNote = null);

    /// <summary>
    /// Fictional reports on real streets around Balham, Wandsworth, Earlsfield and Richmond.
    /// Pin positions come from OpenStreetMap (© OpenStreetMap contributors). A few have no pin,
    /// because using the map is optional.
    /// </summary>
    private static readonly DemoReport[] DemoReports =
    [
        new("Balham High Road", "Outside Balham station, by the bus stop", "BH14", FaultType.LightOut,
            "Completely dark since the weekend. The pavement by the station is very dark at night.",
            0.3, ReportStatus.Received, At(51.443993, -0.152249)),
        new("Bedford Hill", "By the railway bridge", null, FaultType.Flickering,
            "Flashes on and off every few seconds.", 0.8, ReportStatus.Received, At(51.442903, -0.149696)),
        new("Garratt Lane", "Near the entrance to King George's Park", "GL212", FaultType.LightOut,
            null, 1.4, ReportStatus.Received, At(51.452183, -0.194826)),
        new("Earlsfield Road", "Outside number 42", null, FaultType.OnDuringDaylight,
            "On all day, every day, for about a week.", 2.1, ReportStatus.InProgress, At(51.447682, -0.183914),
            "Likely photocell fault. Added to this week's daytime route."),
        new("Trinity Road", "By the zebra crossing near the school", "T088", FaultType.LightOut,
            "The crossing is very dark at school pick-up time.", 2.6, ReportStatus.InProgress, At(51.458491, -0.181983),
            "Priority: next to a school crossing. Crew booked for tonight."),
        new("Wandsworth High Street", "Outside the town hall, by the bench", null, FaultType.Flickering,
            null, 3.2, ReportStatus.Received, At(51.457313, -0.190938)),
        new("Old York Road", "Opposite Wandsworth Town station", "OY07", FaultType.LightOut,
            null, 3.9, ReportStatus.Resolved, At(51.461099, -0.187529),
            "Passed to the lighting contractor.", "Lamp unit replaced and tested."),
        new("Northcote Road", "Outside the bakery, near the post box", null, FaultType.Flickering,
            "Buzzing noise as well as flickering.", 4.5, ReportStatus.InProgress, At(51.454172, -0.164030),
            "Crew booked for a night inspection."),
        new("Nightingale Lane", "Near the entrance to Wandsworth Common", "NL31", FaultType.LightOut,
            "The path into the common is pitch black.", 5.2, ReportStatus.Resolved, At(51.447875, -0.163940),
            "Supply fault found. Referred to the electricity network operator.",
            "Supply restored by the network operator. Light working."),
        new("Lavender Hill", "By the bus stop outside the arts centre", null, FaultType.OnDuringDaylight,
            null, 5.8, ReportStatus.Resolved, At(51.464960, -0.160785),
            "Likely photocell fault.", "Photocell replaced. Light now switches off at dawn."),
        new("St John's Hill", "Outside number 118", "SJ19", FaultType.Flickering,
            null, 6.4, ReportStatus.Received, null),
        new("Replingham Road", "Near Southfields station", null, FaultType.LightOut,
            "Two lights in a row are out.", 7.0, ReportStatus.InProgress, At(51.445037, -0.206522),
            "Both columns are on the same circuit. Electrician booked."),
        new("Putney High Street", "Near the bridge, by the church", "PH03", FaultType.Flickering,
            null, 7.7, ReportStatus.Resolved, At(51.466714, -0.213321),
            "Crew booked for a night inspection.", "Faulty driver replaced. Light now steady."),
        new("Upper Richmond Road", "By the crossing near East Putney station", null, FaultType.LightOut,
            null, 8.3, ReportStatus.Received, At(51.458614, -0.211243)),
        new("Tooting Bec Road", "Near the entrance to the lido", "TB56", FaultType.OnDuringDaylight,
            "Lit all afternoon.", 9.1, ReportStatus.InProgress, At(51.432427, -0.139363),
            "Added to this week's daytime route."),
        new("Ramsden Road", "Opposite Balham Library", null, FaultType.LightOut,
            null, 10.0, ReportStatus.Resolved, At(51.445465, -0.152138),
            "Passed to the lighting contractor.", "Lamp unit replaced and tested."),
        new("George Street, Richmond", "Outside the department store", "RG22", FaultType.Flickering,
            null, 10.6, ReportStatus.Received, At(51.460968, -0.304096)),
        new("Richmond Hill", "By the bench near the viewpoint", null, FaultType.LightOut,
            "A dark stretch of path by the viewpoint.", 11.4, ReportStatus.InProgress, At(51.450754, -0.296943),
            "Heritage lantern. Replacement part ordered."),
        new("Kew Road", "Opposite the gates to Kew Gardens", "KR140", FaultType.OnDuringDaylight,
            null, 12.2, ReportStatus.Resolved, At(51.484085, -0.287253),
            "Likely photocell fault.", "Photocell replaced. Light now switches off at dawn."),
        new("Sheen Lane", "By the level crossing", null, FaultType.LightOut,
            "The crossing is very dark.", 13.0, ReportStatus.Resolved, At(51.465216, -0.266717),
            "Priority: next to a level crossing.", "Lamp unit replaced and tested."),
        new("Hill Street, Richmond", "Near Richmond Bridge", null, FaultType.Flickering,
            null, 14.5, ReportStatus.Resolved, null,
            "Crew booked for a night inspection.", "Loose connection fixed. Light now steady."),
        new("Battersea Rise", "Outside number 90, near the top of the hill", "BR90", FaultType.LightOut,
            null, 16.1, ReportStatus.Resolved, null,
            "Passed to the lighting contractor.", "Lamp unit replaced and tested."),
        new("Magdalen Road", "By the cemetery gates", null, FaultType.LightOut,
            "Very dark walking past the cemetery.", 18.0, ReportStatus.Resolved, null,
            "Crew booked.", "Lamp unit replaced and tested."),
        new("Petersham Road", "By the entrance to the river path", "PR12", FaultType.Flickering,
            null, 20.3, ReportStatus.Resolved, At(51.442897, -0.302918),
            "Crew booked for a night inspection.", "Faulty driver replaced. Light now steady."),
    ];
}
