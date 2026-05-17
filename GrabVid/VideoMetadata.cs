namespace GrabVid;

internal sealed record VideoMetadata(
    string Title,
    string Uploader,
    long? DurationSeconds,
    string Format,
    string WebpageUrl);