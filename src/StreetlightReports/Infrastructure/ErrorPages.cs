namespace StreetlightReports.Infrastructure;

public static class ErrorPages
{
    /// <summary>
    /// When a response is an error with no body (404, 429 and so on), people get a friendly
    /// HTML page and API clients get JSON "problem details" (RFC 9457) instead.
    /// </summary>
    public static WebApplication UseFriendlyStatusCodePages(this WebApplication app)
    {
        app.UseWhen(IsApiRequest, api => api.UseStatusCodePages());
        app.UseWhen(context => !IsApiRequest(context), site => site.UseStatusCodePagesWithReExecute("/error/{0}"));
        return app;
    }

    private static bool IsApiRequest(HttpContext context) => context.Request.Path.StartsWithSegments("/api");
}
