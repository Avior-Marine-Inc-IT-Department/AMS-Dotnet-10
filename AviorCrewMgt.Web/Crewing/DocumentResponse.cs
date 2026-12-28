using AviorCrewMgt.Application.Crewing;
using Microsoft.Net.Http.Headers;

namespace AviorCrewMgt.Web.Crewing;

internal static class DocumentResponse
{
    public static async Task WriteAsync(HttpResponse response, CrewDocumentFile file, Stream source,
        bool download, CancellationToken ct)
    {
        var header = new byte[Math.Min(file.Length, 8)];
        await source.ReadExactlyAsync(header, ct);
        var (type, extension) = Identify(header, file.ContentType);
        response.Headers.CacheControl = "no-store, private";
        response.Headers.XContentTypeOptions = "nosniff";
        response.Headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'self'";
        if (!download && type is null)
        {
            response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            return;
        }

        var disposition = new ContentDispositionHeaderValue(download ? "attachment" : "inline");
        disposition.SetHttpFileName($"document-{file.Id}.{extension}");
        response.GetTypedHeaders().ContentDisposition = disposition;
        response.ContentType = download ? "application/octet-stream" : type;
        response.ContentLength = file.Length;
        await response.Body.WriteAsync(header, ct);
        await source.CopyToAsync(response.Body, ct);
    }

    private static (string? Type, string Extension) Identify(byte[] header, string? declaredType)
    {
        if (header.AsSpan().StartsWith("%PDF-"u8)) return ("application/pdf", "pdf");
        if (header is [0xff, 0xd8, 0xff, ..]) return ("image/jpeg", "jpg");
        if (header is [137, 80, 78, 71, 13, 10, 26, 10]) return ("image/png", "png");
        if (header is [0xd0, 0xcf, 0x11, 0xe0, 0xa1, 0xb1, 0x1a, 0xe1] &&
            string.Equals(declaredType, "application/vnd.ms-excel", StringComparison.OrdinalIgnoreCase))
            return (null, "xls");
        return (null, "bin");
    }
}
