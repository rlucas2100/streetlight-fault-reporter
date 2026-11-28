using System.ComponentModel.DataAnnotations;
using StreetlightReports.Domain;

namespace StreetlightReports.Services;

/// <summary>
/// What a resident sends us, from the web form or the JSON API.
/// </summary>
/// <remarks>
/// Only these properties can be filled from a request, so nobody can sneak in
/// "Status=Resolved" (over-posting; Laravel guards against the same thing with $fillable).
/// The attributes are the validation rules (Laravel: the rules() of a Form Request).
/// Messages follow the GOV.UK Design System: tell people what to do, not what they did wrong.
/// </remarks>
public sealed class ReportInput : IValidatableObject
{
    [Required(ErrorMessage = "Enter the name of the street")]
    [StringLength(100, ErrorMessage = "Street name must be 100 characters or fewer")]
    public string? StreetName { get; set; }

    [Required(ErrorMessage = "Enter something near the light, like a shop, bus stop or house number")]
    [StringLength(150, ErrorMessage = "Landmark must be 150 characters or fewer")]
    public string? Landmark { get; set; }

    [StringLength(20, ErrorMessage = "Lamp post number must be 20 characters or fewer")]
    [RegularExpression(
        @"^[A-Za-z0-9 \-/]*$",
        ErrorMessage = "Lamp post number must only include letters, numbers, spaces, hyphens and slashes")]
    public string? LampPostNumber { get; set; }

    /// <remarks>
    /// Nullable on purpose: a non-nullable enum would default to its first value, so
    /// [Required] could never fail and a missing answer would be saved as "Light out".
    /// [EnumDataType] rejects numbers that are not one of our fault types, like 99.
    /// </remarks>
    [Required(ErrorMessage = "Select what is wrong with the light")]
    [EnumDataType(typeof(Domain.FaultType), ErrorMessage = "Select what is wrong with the light")]
    public FaultType? FaultType { get; set; }

    [StringLength(500, ErrorMessage = "Description must be 500 characters or fewer")]
    public string? Description { get; set; }

    /// <summary>
    /// Where the resident put the pin on the map, if they used it. The map's JavaScript fills
    /// these in; without JavaScript they stay empty and the text fields are enough.
    /// </summary>
    [Range(-90, 90, ErrorMessage = "Put the pin on the map again, or remove it")]
    public double? Latitude { get; set; }

    [Range(-180, 180, ErrorMessage = "Put the pin on the map again, or remove it")]
    public double? Longitude { get; set; }

    /// <summary>
    /// Rules that involve more than one field (Laravel: the withValidator() hook of a Form Request).
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Latitude.HasValue != Longitude.HasValue)
        {
            yield return new ValidationResult("Put the pin on the map again, or remove it", [nameof(Latitude)]);
        }
        else if (Latitude is { } latitude && Longitude is { } longitude && !ServiceArea.Contains(latitude, longitude))
        {
            yield return new ValidationResult(
                "Put the pin somewhere in Wandsworth or Richmond. This service only covers those two boroughs",
                [nameof(Latitude)]);
        }
    }

    /// <summary>The pin as one value, or null when the map was not used.</summary>
    public MapPin? Pin => Latitude is { } latitude && Longitude is { } longitude ? new MapPin(latitude, longitude) : null;
}
