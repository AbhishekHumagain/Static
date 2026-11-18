using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http;

namespace Static.Infrastructure.Common;

/// <summary>Finds the address of the browser behind the reverse proxies in front of the API.</summary>
public static class ClientAddressResolver
{
    /// <summary>
    /// The client's address, or the connection's own address when there is no usable
    /// forwarding header (a request made directly to the API).
    /// <para>
    /// Each proxy appends the address it received the request from to
    /// <c>X-Forwarded-For</c>. Reading from the right and skipping private addresses (the
    /// proxies themselves, on the container network) finds the address the outermost
    /// proxy saw. Anything a client writes into the header itself sits to the left of
    /// that and is never reached, so the result cannot be forged.
    /// </para>
    /// </summary>
    public static string Resolve(HttpContext http)
    {
        var forwarded = http.Request.Headers["X-Forwarded-For"].ToString();

        foreach (var entry in forwarded
                     .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                     .Reverse())
        {
            if (IPAddress.TryParse(entry, out var address) && !IsPrivate(address))
                return address.ToString();
        }

        return http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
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
