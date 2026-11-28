using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace StreetlightReports.Infrastructure;

/// <summary>A field shown in the error summary: which validation key, and which element to link to.</summary>
public sealed record ErrorSummaryField(string Key, string TargetId);

public static class FormHelpers
{
    /// <summary>The first error message for a field, or null when the field is valid.</summary>
    /// <remarks>Laravel equivalent: $errors->first('street_name').</remarks>
    public static string? ErrorFor(this ModelStateDictionary modelState, string key) =>
        modelState.TryGetValue(key, out var entry) && entry.Errors.Count > 0
            ? entry.Errors[0].ErrorMessage
            : null;

    /// <summary>
    /// Builds an aria-describedby value from the ids that are actually on the page, so screen
    /// readers announce the hint and any error after the label. Returns null when there are
    /// none, and Razor then leaves the attribute out entirely.
    /// </summary>
    public static string? DescribedBy(params string?[] ids)
    {
        var present = ids.Where(id => !string.IsNullOrEmpty(id)).ToArray();
        return present.Length == 0 ? null : string.Join(' ', present);
    }

    /// <summary>A coordinate written with a dot as the decimal separator, whatever the culture.</summary>
    public static string? Coordinate(double? value) =>
        value?.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
}
