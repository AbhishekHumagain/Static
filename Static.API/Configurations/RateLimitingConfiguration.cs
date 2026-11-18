using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Static.API.Configurations;

/// <summary>
/// Request limits for the endpoints that are worth attacking or expensive to serve.
/// <para>
/// Applied per endpoint with <c>[EnableRateLimiting(RateLimitPolicies.X)]</c>; everything
/// else is unlimited. The numbers are sized for a class sharing one public address (a
/// campus network): generous enough that a room of students signing in together is not
/// locked out, small enough that guessing passwords or burning CPU is not practical.
/// </para>
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>Sign-in, token refresh and the Google exchange. Per client address.</summary>
    public const string Auth = "auth";

    /// <summary>Creating an account: registration and accepting an invitation. Per client address.</summary>
    public const string Signup = "signup";

    /// <summary>Checking a password the caller claims to know. Per user.</summary>
    public const string Password = "password";

    /// <summary>Running code on the server. Per user.</summary>
    public const string CodeExecution = "code-execution";

    /// <summary>Rendering a diagram. Per user; the editor's live preview calls it as you type.</summary>
    public const string Render = "render";
}

/// <summary>Registers the limits named in <see cref="RateLimitPolicies"/>.</summary>
public static class RateLimitingConfiguration
{
    /// <summary>Adds the rate limiter and its policies.</summary>
    public static IServiceCollection AddOrionRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, ct) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();

                await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title  = "Too many requests",
                    Detail = "Too many attempts. Please wait a moment and try again."
                }, ct);
            };

            options.AddPolicy(RateLimitPolicies.Auth, http => Window(ClientAddress(http), permits: 60, TimeSpan.FromMinutes(1)));
            options.AddPolicy(RateLimitPolicies.Signup, http => Window(ClientAddress(http), permits: 60, TimeSpan.FromHours(1)));
            options.AddPolicy(RateLimitPolicies.Password, http => Window(UserOrAddress(http), permits: 5, TimeSpan.FromMinutes(10)));
            options.AddPolicy(RateLimitPolicies.CodeExecution, http => Window(UserOrAddress(http), permits: 30, TimeSpan.FromMinutes(1)));
            options.AddPolicy(RateLimitPolicies.Render, http => Window(UserOrAddress(http), permits: 120, TimeSpan.FromMinutes(1)));
        });

        return services;
    }

    private static RateLimitPartition<string> Window(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window      = window,
            QueueLimit  = 0
        });

    private static string UserOrAddress(HttpContext http) =>
        http.User.FindFirstValue(ClaimTypes.NameIdentifier) is { Length: > 0 } userId
            ? $"user:{userId}"
            : ClientAddress(http);

    /// <summary>
    /// The address of the browser, not of the proxy in front of the API.
    /// <para>
    /// The API sits behind one or two reverse proxies, each of which appends the address it
    /// received the request from to <c>X-Forwarded-For</c>. Reading from the right and
    /// skipping private addresses (the proxies themselves, on the container network)
    /// finds the address the outermost proxy saw. Anything a client puts in the header
    /// itself ends up to the left of that and is never reached, so it cannot be used to
    /// dodge the limit or to exhaust someone else's.
    /// </para>
    /// </summary>
    private static string ClientAddress(HttpContext http)
    {
        var forwarded = http.Request.Headers["X-Forwarded-For"].ToString();

        foreach (var entry in forwarded.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Reverse())
        {
            if (IPAddress.TryParse(entry, out var address) && !IsPrivate(address))
                return $"ip:{address}";
        }

        return $"ip:{http.Connection.RemoteIpAddress}";
    }

    private static bool IsPrivate(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address)) return true;

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return b[0] == 10
                || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 192 && b[1] == 168)
                || (b[0] == 169 && b[1] == 254);
        }

        return address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal;
    }
}
