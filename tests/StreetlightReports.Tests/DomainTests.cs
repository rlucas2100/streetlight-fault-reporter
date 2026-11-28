using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using StreetlightReports.Domain;
using StreetlightReports.Services;

namespace StreetlightReports.Tests;

/// <summary>Plain unit tests: no web server and no database, just the rules.</summary>
public class DomainTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 21, 0, 0, DateTimeKind.Utc);

    private static FaultReport NewReport(MapPin? pin = null) =>
        FaultReport.Submit("SL-TEST22", "Garratt Lane", "Opposite the bus garage", null, FaultType.LightOut, null, pin, Now);

    [Fact]
    public void A_report_keeps_its_map_pin_and_rounds_it()
    {
        var report = NewReport(new MapPin(51.4523451111, -0.1948259999).Rounded());

        Assert.Equal(new MapPin(51.452345, -0.194826), report.Pin);
    }

    [Fact]
    public void A_pin_outside_the_service_area_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewReport(new MapPin(48.8566, 2.3522))); // Paris
    }

    [Theory]
    [InlineData(51.4440, -0.1522, true)]   // Balham station
    [InlineData(51.4610, -0.3041, true)]   // George Street, Richmond
    [InlineData(51.5074, -0.1278, false)]  // Trafalgar Square, north of the area
    [InlineData(51.4400, -0.0500, false)]  // Lewisham, east of the area
    public void The_service_area_covers_Wandsworth_and_Richmond(double latitude, double longitude, bool inside)
    {
        Assert.Equal(inside, ServiceArea.Contains(latitude, longitude));
    }

    [Fact]
    public void A_pin_must_have_both_coordinates()
    {
        var errors = Validate(ValidInput() with { Latitude = 51.44, Longitude = null });

        Assert.Contains("Put the pin on the map again, or remove it", errors);
    }

    [Fact]
    public void A_pin_outside_Wandsworth_and_Richmond_is_a_validation_error()
    {
        var errors = Validate(ValidInput() with { Latitude = 48.8566, Longitude = 2.3522 });

        Assert.Contains("Put the pin somewhere in Wandsworth or Richmond. This service only covers those two boroughs", errors);
    }

    [Fact]
    public void A_pin_inside_the_area_is_valid()
    {
        Assert.Empty(Validate(ValidInput() with { Latitude = 51.457313, Longitude = -0.190938 }));
    }

    private static ReportInputRecord ValidInput() =>
        new("Wandsworth High Street", "Outside the town hall", FaultType.Flickering, null, null);

    private static List<string> Validate(ReportInputRecord values) => Validate(new ReportInput
    {
        StreetName = values.StreetName,
        Landmark = values.Landmark,
        FaultType = values.FaultType,
        Latitude = values.Latitude,
        Longitude = values.Longitude,
    });

    private sealed record ReportInputRecord(
        string StreetName, string Landmark, FaultType FaultType, double? Latitude, double? Longitude);

    [Fact]
    public void A_new_report_is_received_and_has_one_history_entry()
    {
        var report = NewReport();

        Assert.Equal(ReportStatus.Received, report.Status);
        var change = Assert.Single(report.StatusChanges);
        Assert.Null(change.FromStatus);
        Assert.Equal(ReportStatus.Received, change.ToStatus);
        Assert.Equal(StatusChange.Resident, change.ChangedBy);
    }

    [Fact]
    public void A_report_moves_forward_one_step_at_a_time_and_records_each_change()
    {
        var report = NewReport();

        report.MoveTo(ReportStatus.InProgress, "a@example.org", "Crew booked", Now.AddHours(10));
        report.MoveTo(ReportStatus.Resolved, "b@example.org", null, Now.AddDays(2));

        Assert.Equal(ReportStatus.Resolved, report.Status);
        Assert.Equal(Now.AddDays(2), report.LastUpdatedAtUtc);
        Assert.Equal(
            new[] { ReportStatus.Received, ReportStatus.InProgress, ReportStatus.Resolved },
            report.StatusChanges.Select(change => change.ToStatus));
        Assert.Equal("Crew booked", report.StatusChanges[1].Note);
    }

    [Theory]
    [InlineData(ReportStatus.Received)]
    [InlineData(ReportStatus.Resolved)]
    public void A_received_report_cannot_skip_a_step_or_stand_still(ReportStatus target)
    {
        var report = NewReport();

        Assert.Throws<InvalidOperationException>(() => report.MoveTo(target, "a@example.org", null, Now));
        Assert.Single(report.StatusChanges);
    }

    [Fact]
    public void A_resolved_report_cannot_move_again()
    {
        var report = NewReport();
        report.MoveTo(ReportStatus.InProgress, "a@example.org", null, Now);
        report.MoveTo(ReportStatus.Resolved, "a@example.org", null, Now);

        Assert.Null(report.Status.Next());
        Assert.Throws<InvalidOperationException>(() => report.MoveTo(ReportStatus.InProgress, "a@example.org", null, Now));
    }

    [Fact]
    public void References_are_random_and_use_only_unambiguous_characters()
    {
        var pattern = new Regex("^SL-[23456789ABCDEFGHJKMNPQRSTVWXYZ]{6}$");
        var references = Enumerable.Range(0, 2000).Select(_ => ReferenceGenerator.Create()).ToList();

        Assert.All(references, reference => Assert.Matches(pattern, reference));
        Assert.True(references.Distinct().Count() > 1990, "References should almost never repeat.");
    }

    [Fact]
    public void References_typed_in_lower_case_are_understood()
    {
        Assert.Equal("SL-7K4M2Q", ReferenceGenerator.Normalise("  sl-7k4m2q "));
    }

    [Fact]
    public void A_complete_report_passes_validation()
    {
        Assert.Empty(Validate(new ReportInput
        {
            StreetName = "Balham High Road",
            Landmark = "Outside the station",
            LampPostNumber = "BH-14/2",
            FaultType = FaultType.Flickering,
        }));
    }

    [Fact]
    public void Validation_explains_each_problem_in_plain_english()
    {
        var errors = Validate(new ReportInput
        {
            StreetName = "   ",
            Landmark = null,
            LampPostNumber = "<script>",
            FaultType = (FaultType)99,
            Description = new string('x', 501),
        });

        Assert.Contains("Enter the name of the street", errors);
        Assert.Contains("Enter something near the light, like a shop, bus stop or house number", errors);
        Assert.Contains("Lamp post number must only include letters, numbers, spaces, hyphens and slashes", errors);
        Assert.Contains("Select what is wrong with the light", errors);
        Assert.Contains("Description must be 500 characters or fewer", errors);
    }

    [Fact]
    public void A_missing_fault_type_is_an_error_rather_than_defaulting_to_light_out()
    {
        var errors = Validate(new ReportInput { StreetName = "A road", Landmark = "A landmark", FaultType = null });

        Assert.Contains("Select what is wrong with the light", errors);
    }

    private static List<string> Validate(ReportInput input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return results.Select(result => result.ErrorMessage!).ToList();
    }
}
