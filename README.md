# GrabVid

Interactive CLI for downloading videos via [yt-dlp](https://github.com/yt-dlp/yt-dlp) with a guided step-by-step experience.

Paste a URL, confirm the video details, pick a destination folder, and watch the progress bar — that's it.

## Requirements

- [.NET 10 SDK or runtime](https://dotnet.microsoft.com/download)
- `yt-dlp` — installed automatically on first run if missing (requires Homebrew on macOS, pip3 on Linux, or downloads the `.exe` on Windows)

## Installation

```bash
dotnet tool install -g GrabVid
```

To upgrade to the latest version:

```bash
dotnet tool update -g GrabVid
```

To uninstall:

```bash
dotnet tool uninstall -g GrabVid
```

## Usage

```bash
grabvid
```

The tool walks you through five steps:

1. **yt-dlp check** — detects whether yt-dlp is installed; offers to install it automatically if not
2. **URL input** — prompts for a video URL and validates it with yt-dlp before continuing
3. **Metadata** — fetches and displays the video title, uploader, duration, and format in a table
4. **Destination** — prompts for a download folder; creates it if it doesn't exist
5. **Download** — streams the file with a live progress bar showing percentage, speed, and ETA

GrabVid supports every site that yt-dlp supports — YouTube, Instagram, TikTok, Twitter/X, Vimeo, Twitch, Reddit, and [1000+ more](https://github.com/yt-dlp/yt-dlp/blob/master/supportedsites.md).

## Supported platforms

| Platform | yt-dlp auto-install method |
|---|---|
| macOS (Homebrew) | `brew install yt-dlp` |
| macOS (no Homebrew) | `pip3 install yt-dlp` |
| Linux | `pip3 install yt-dlp` |
| Windows | Downloads `yt-dlp.exe` from GitHub releases |

## License

MIT