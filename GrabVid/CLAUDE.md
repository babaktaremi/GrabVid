
### /dl — universal video download

Shells out to `yt-dlp`, which supports 1000+ sites (YouTube, Instagram, TikTok, Twitter/X, Vimeo, Twitch, Reddit, and more).

Flow:
1. Runs `yt-dlp --print %(title)s` to fetch the title without downloading
2. Downloads to a unique temp directory using `video.%(ext)s` as the output template; stderr is read line-by-line concurrently and logged via `ILogger<Program>` so progress appears in the console in real time
3. Streams the file to the HTTP response with correct `Content-Type` and `Content-Disposition`
4. Deletes the temp directory in a `finally` block

yt-dlp must be installed and on `$PATH`:

```bash
brew install yt-dlp   # macOS
```

