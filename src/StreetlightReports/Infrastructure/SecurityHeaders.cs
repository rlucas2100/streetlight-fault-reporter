namespace StreetlightReports.Infrastructure;

/// <summary>
/// Adds the browser security headers recommended by the OWASP Secure Headers Project.
/// </summary>
public static class SecurityHeaders
{
    public static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        // Content Security Policy: the browser may only load scripts, styles, fonts and images
        // from this site. Inline <script> and style="" are blocked, which shuts the door on most
        // cross-site scripting (XSS) even if an attacker manages to inject some HTML.
        var contentSecurityPolicy = string.Join("; ",
            "default-src 'self'",
            "script-src 'self'",
            "style-src 'self'",
            // Map tiles are images from OpenStreetMap's tile server; nothing else is allowed in.
            $"img-src 'self' {MapSettings.TileServer}",
            "font-src 'self'",
            // `dotnet watch` refreshes the browser over a WebSocket, so allow that in development only.
            app.Environment.IsDevelopment() ? "connect-src 'self' ws: wss:" : "connect-src 'self'",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'");

        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = contentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";                    // don't guess file types
            headers.XFrameOptions = "DENY";                             // no clickjacking via iframes
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            // Only this site may ask for the visitor's location (for "Use my location"); the
            // browser still asks the visitor first. Camera, microphone and so on stay switched off.
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(self), payment=(), usb=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            await next(context);
        });

        return app;
    }
}
