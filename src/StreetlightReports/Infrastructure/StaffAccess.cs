namespace StreetlightReports.Infrastructure;

/// <summary>
/// Names used for staff authorisation. Pages in the /Staff folder require the policy,
/// and the policy requires the role. (Laravel: a Gate or a route middleware group.)
/// </summary>
public static class StaffAccess
{
    public const string Role = "Staff";
    public const string Policy = "StaffOnly";
}
