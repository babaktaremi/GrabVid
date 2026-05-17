using System.Text.Json;

namespace GrabVid;

internal static class MetadataParser
{
    public static VideoMetadata Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var title = root.TryGetProperty("title", out var t) ? t.GetString() ?? "Unknown" : "Unknown";
        var uploader = root.TryGetProperty("uploader", out var u) ? u.GetString() ?? "Unknown" : "Unknown";
        var webpageUrl = root.TryGetProperty("webpage_url", out var w) ? w.GetString() ?? string.Empty : string.Empty;

        long? durationSeconds = null;
        if (root.TryGetProperty("duration", out var d) && d.ValueKind != JsonValueKind.Null)
        {
            if (d.TryGetInt64(out var secs))
                durationSeconds = secs;
            else if (d.TryGetDouble(out var secsD))
                durationSeconds = (long)secsD;
        }

        var format = "best";
        if (root.TryGetProperty("formats", out var formats) &&
            formats.ValueKind == JsonValueKind.Array &&
            formats.GetArrayLength() > 0)
        {
            var last = formats[formats.GetArrayLength() - 1];
            if (last.TryGetProperty("format", out var f))
                format = f.GetString() ?? "best";
        }
        else if (root.TryGetProperty("format", out var fDirect))
        {
            format = fDirect.GetString() ?? "best";
        }

        return new VideoMetadata(title, uploader, durationSeconds, format, webpageUrl);
    }
}