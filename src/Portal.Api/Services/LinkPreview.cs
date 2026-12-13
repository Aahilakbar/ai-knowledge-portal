using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Portal.Api.Services;

/// <summary>
/// Finds the share-preview image a page publishes about itself (Open Graph / Twitter card), the same picture
/// messaging apps show for a pasted link. Only the image address is stored; the picture stays on the provider's site.
/// </summary>
public partial class LinkPreview(IHttpClientFactory http, ILogger<LinkPreview> log)
{
    public const string ClientName = "preview";
    const int MaxBytes = 700_000;
    static readonly string[] Keys = ["og:image:secure_url", "og:image", "og:image:url", "twitter:image", "twitter:image:src"];

    [GeneratedRegex(@"<meta\b[^>]*>", RegexOptions.IgnoreCase)] private static partial Regex MetaTag();
    [GeneratedRegex(@"\b(property|name|content)\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", RegexOptions.IgnoreCase)] private static partial Regex Attr();

    public async Task<string?> FindImageAsync(string? pageUrl, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(pageUrl, UriKind.Absolute, out var uri)) return null;
        try
        {
            var client = http.CreateClient(ClientName);
            // Redirects are followed by hand so every hop is checked: staff-supplied links must never reach internal addresses.
            for (var hop = 0; hop < 5; hop++)
            {
                if (uri.Scheme != Uri.UriSchemeHttps || !await IsPublicHostAsync(uri.Host, ct)) return null;
                using var res = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
                if ((int)res.StatusCode is >= 300 and < 400 && res.Headers.Location is { } next) { uri = new Uri(uri, next); continue; }
                if (!res.IsSuccessStatusCode || res.Content.Headers.ContentType?.MediaType?.Contains("html") != true) return null;
                return Extract(await ReadHeadAsync(res, ct), uri);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or SocketException)
        {
            log.LogInformation("No preview image for {Host}: {Reason}", uri.Host, ex.Message);
        }
        return null;
    }

    static async Task<string> ReadHeadAsync(HttpResponseMessage res, CancellationToken ct)
    {
        await using var stream = await res.Content.ReadAsStreamAsync(ct);
        var buffer = new byte[MaxBytes];
        var total = 0;
        int read;
        while (total < MaxBytes && (read = await stream.ReadAsync(buffer.AsMemory(total, MaxBytes - total), ct)) > 0) total += read;
        return Encoding.UTF8.GetString(buffer, 0, total);
    }

    public static string? Extract(string html, Uri page)
    {
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match tag in MetaTag().Matches(html))
        {
            string? key = null, content = null;
            foreach (Match a in Attr().Matches(tag.Value))
            {
                var value = a.Groups[2].Success ? a.Groups[2].Value : a.Groups[3].Success ? a.Groups[3].Value : a.Groups[4].Value;
                if (a.Groups[1].Value.Equals("content", StringComparison.OrdinalIgnoreCase)) content = value; else key ??= value;
            }
            if (key is not null && !string.IsNullOrWhiteSpace(content)) found.TryAdd(key.Trim(), WebUtility.HtmlDecode(content.Trim()));
        }
        foreach (var k in Keys)
            if (found.TryGetValue(k, out var v) && Uri.TryCreate(page, v, out var img) && img.Scheme == Uri.UriSchemeHttps && img.AbsoluteUri.Length <= 1000)
                return img.AbsoluteUri;
        return null;
    }

    static async Task<bool> IsPublicHostAsync(string host, CancellationToken ct)
    {
        var addresses = IPAddress.TryParse(host, out var literal) ? [literal] : await Dns.GetHostAddressesAsync(host, ct);
        return addresses.Length > 0 && addresses.All(IsPublic);
    }

    static bool IsPublic(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip)) return false;
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) return !(ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal || ip.IsIPv6Multicast);
        var b = ip.GetAddressBytes();
        return !(b[0] is 0 or 10 or 127 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] is >= 64 and <= 127) || b[0] >= 224);
    }
}
