using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace StreetlightReports.Infrastructure;

/// <summary>How many requests are allowed in each time window. Values come from appsettings.json.</summary>
public sealed class RateLimitSettings
{
    /// <remarks>
    /// Every post counts, including ones with validation errors, and several residents may
    /// share one IP address (offices, mobile networks), so the limit is deliberately generous.
    /// </remarks>
    public WindowLimit Submissions { get; set; } = new(10, 10);

    public WindowLimit SignIn { get; set; } = new(10, 5);

    public StreetLookupLimit StreetLookup { get; set; } = new();
}

/// <summary>
/// Nominatim allows one request per second from the whole application, so the street lookup
/// shares one allowance between everyone. Extra requests wait briefly in a queue.
/// </summary>
public sealed class StreetLookupLimit
{
    public int PermitsPerSecond { get; set; } = 1;

    public int QueueLimit { get; set; } = 5;
}

public sealed record WindowLimit(int PermitLimit, double WindowMinutes)
{
    // Parameterless constructor so the configuration binder can create it.
    public WindowLimit() : this(0, 0)
    {
    }
}

/// <summary>
/// Limits how often one IP address can send reports or try to sign in. This protects the
/// service from spam and password guessing (OWASP: automated threats, brute force).
/// Laravel equivalent: the throttle middleware.
/// </summary>
public static class RateLimiting
{
    public const string Submissions = "submissions";
    public const string SignIn = "sign-in";
    public const string StreetLookup = "street-lookup";

    public static IServiceCollection AddStreetlightRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitSettings>().BindConfiguration("RateLimiting");

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Tell well-behaved clients when they can try again. The status code pages
            // middleware then adds a friendly HTML page, or JSON problem details for the API.
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };

            options.AddPolicy(Submissions, context => LimitPostsPerIp(context, Submissions, settings => settings.Submissions));
            options.AddPolicy(SignIn, context => LimitPostsPerIp(context, SignIn, settings => settings.SignIn));

            // One shared partition for every visitor, so the app as a whole never calls Nominatim
            // more than once a second.
            options.AddPolicy(StreetLookup, context =>
            {
                var limit = context.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value.StreetLookup;
                return RateLimitPartition.GetFixedWindowLimiter("all-visitors", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limit.PermitsPerSecond,
                    Window = TimeSpan.FromSeconds(1),
                    QueueLimit = limit.QueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                });
            });
        });

        return services;
    }

    /// <summary>Only form posts count: looking at a page is never limited.</summary>
    private static RateLimitPartition<string> LimitPostsPerIp(
        HttpContext context,
        string policyName,
        Func<RateLimitSettings, WindowLimit> chooseLimit)
    {
        if (!HttpMethods.IsPost(context.Request.Method))
        {
            return RateLimitPartition.GetNoLimiter($"{policyName}:not-a-post");
        }

        var limit = chooseLimit(context.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value);
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter($"{policyName}:{clientIp}", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit.PermitLimit,
            Window = TimeSpan.FromMinutes(limit.WindowMinutes),
            QueueLimit = 0,
        });
    }
}
