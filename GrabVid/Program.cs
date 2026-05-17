using GrabVid;
using Spectre.Console;

var ytDlp = new YtDlpService();


if (!ytDlp.CheckInstalled())
{
    if (!ConsoleUi.AskInstallPermission())
    {
        AnsiConsole.MarkupLine("[grey]Manual install: https://github.com/yt-dlp/yt-dlp#installation[/]");
        return 1;
    }

    bool installed = await ConsoleUi.ShowInstallProgressAsync(cb => ytDlp.InstallAsync(cb));

    if (!installed || !ytDlp.CheckInstalled())
    {
        ConsoleUi.ShowError("Installation failed. Install yt-dlp manually: https://github.com/yt-dlp/yt-dlp#installation");
        return 1;
    }

    AnsiConsole.MarkupLine("[green]yt-dlp installed successfully![/]");
}


string url;

string cookieFilePath;


while (true)
{
    cookieFilePath = ConsoleUi.AskForCookieFile() ?? string.Empty;
    url = ConsoleUi.AskForUrl();
    ConsoleUi.ShowValidating();

    var (valid, validationError) = await ytDlp.ValidateUrlAsync(url,cookieFilePath);
    if (valid) break;

    ConsoleUi.ShowError(string.IsNullOrWhiteSpace(validationError)
        ? "yt-dlp could not process that URL."
        : validationError);
    AnsiConsole.MarkupLine("[grey]Please try a different URL.[/]");
}



var (metaOk, metaJson, metaError) = await ytDlp.FetchMetadataAsync(url, cookieFilePath);
if (!metaOk)
{
    ConsoleUi.ShowError($"Could not fetch metadata: {metaError}");
    return 1;
}

VideoMetadata metadata;
try
{
    metadata = MetadataParser.Parse(metaJson);
}
catch (Exception ex)
{
    ConsoleUi.ShowError($"Could not parse metadata: {ex.Message}");
    return 1;
}

ConsoleUi.DisplayMetadata(metadata);


string destination;
while (true)
{
    destination = ConsoleUi.AskForDestination();
    if (ConsoleUi.ConfirmDestination(destination)) break;
}


int exitCode = 0;
await ConsoleUi.ShowDownloadProgressAsync(
    async onOutputLine => await ytDlp.DownloadAsync(url, destination, onOutputLine, cookieFilePath),
    (success, error) =>
    {
        if (success)
            ConsoleUi.ShowSuccess(destination);
        else
        {
            ConsoleUi.ShowError(error);
            exitCode = 1;
        }
    });

return exitCode;