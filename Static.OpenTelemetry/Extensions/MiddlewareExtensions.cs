using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace Static.OpenTelemetry.Extensions;

public static class MiddlewareExtensions
{
    /// <summary>
    /// Adds Serilog request logging middleware to the application pipeline, enriching diagnostic context with HTTP request and response details.
    /// </summary>
    /// <param name="builder">The <see cref="IApplicationBuilder"/> used to configure the application's request pipeline.</param>
    /// <param name="configuration">The application's <see cref="IConfiguration"/> instance, used to retrieve the list of blacklisted headers.</param>
    /// <remarks>
    /// This method configures the middleware to:
    /// <list type="bullet">
    /// <item>Log route values from the incoming HTTP request.</item>
    /// <item>Include query parameters, with the value of any that is a credential by name replaced.</item>
    /// <item>Capture request and response headers, with credential headers (Authorization, Cookie, …) and any listed under "OpenTelemetry:RedactedHeaders" replaced.</item>
    /// <item>Utilize Serilog's diagnostic context for enriching log entries with detailed HTTP context information.</item>
    /// </list>
    /// </remarks>

    public static void UseStaticSerilogRequestLogging(this IApplicationBuilder builder, IConfiguration configuration)
    {
        // Always redacted, whatever the configuration says: these carry the credential
        // itself. A deployment can add to the list but cannot take anything off it.
        var redactedHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Authorization", "Proxy-Authorization", "Cookie", "Set-Cookie", "X-Api-Key"
        };
        redactedHeaders.UnionWith(configuration.GetSection("OpenTelemetry:RedactedHeaders").Get<string[]>() ?? []);

        builder.UseSerilogRequestLogging(options =>
        {
            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                // Route values and query strings carry secrets too: an invitation token is
                // a route value, and SignalR sends the access token as ?access_token=.
                diagnosticContext.Set(
                    "Request_Code_Routes",
                    httpContext.Request.RouteValues.ToDictionary(
                        r => r.Key,
                        r => IsSecretName(r.Key) ? Redacted : r.Value?.ToString()));

                foreach (var query in httpContext.Request.Query)
                {
                    diagnosticContext.Set(
                        $"Request_Query_{query.Key}",
                        IsSecretName(query.Key) ? Redacted : query.Value.ToString());
                }

                foreach (var header in httpContext.Request.Headers)
                {
                    diagnosticContext.Set(
                        $"Request_Header_{header.Key}",
                        redactedHeaders.Contains(header.Key) ? Redacted : header.Value.ToString());
                }

                foreach (var header in httpContext.Response.Headers)
                {
                    diagnosticContext.Set(
                        $"Response_Header_{header.Key}",
                        redactedHeaders.Contains(header.Key) ? Redacted : header.Value.ToString());
                }
            };
        });
    }

    private const string Redacted = "[redacted]";

    /// <summary>
    /// Whether a route value or query parameter is a credential by its name: tokens,
    /// codes exchanged for tokens, passwords and secrets.
    /// </summary>
    private static bool IsSecretName(string name) =>
        name.Contains("token", StringComparison.OrdinalIgnoreCase)
        || name.Contains("password", StringComparison.OrdinalIgnoreCase)
        || name.Contains("secret", StringComparison.OrdinalIgnoreCase)
        || name.Equals("code", StringComparison.OrdinalIgnoreCase);
}