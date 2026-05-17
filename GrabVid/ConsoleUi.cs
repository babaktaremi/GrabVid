using Spectre.Console;

namespace GrabVid;

internal static class ConsoleUi
{
    public static bool AskInstallPermission()
    {
        AnsiConsole.MarkupLine("[yellow]yt-dlp[/] is not installed.");
        return AnsiConsole.Confirm("Would you like GrabVid to install it now?", defaultValue: true);
    }

    public static async Task<bool> ShowInstallProgressAsync(Func<Action<string>, Task<bool>> install)
    {
        return await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("green"))
            .StartAsync("Installing yt-dlp...", async ctx =>
            {
                return await install(line =>
                {
                    if (!string.IsNullOrWhiteSpace(line))
                        ctx.Status(Markup.Escape(line.Length > 80 ? line[..80] + "…" : line));
                    AnsiConsole.MarkupLine($"  [grey]{Markup.Escape(line)}[/]");
                });
            });
    }

    public static string AskForUrl()
    {
        while (true)
        {
            var url = AnsiConsole.Ask<string>("[bold]Enter the URL to download:[/]").Trim();
            if (!string.IsNullOrEmpty(url))
                return url;
            AnsiConsole.MarkupLine("[red]URL cannot be empty. Please try again.[/]");
        }
    }

    public static string? AskForCookieFile()
    {
        while (true)
        {
            var path = AnsiConsole.Prompt(
                new TextPrompt<string>(
                    "[bold]Enter cookie file path[/] [grey](optional — press Enter to skip)\n  Tip: use the [link]Get cookies.txt LOCALLY[/] Chrome extension to export your cookies:[/]")
                    .AllowEmpty()).Trim();

            if (string.IsNullOrEmpty(path))
                return null;

            if (File.Exists(path))
                return path;

            AnsiConsole.MarkupLine($"[red]File not found:[/] {Markup.Escape(path)} — please check the path and try again.");
        }
    }

    public static void ShowValidating()
    {
        AnsiConsole.MarkupLine("[grey]Validating URL with yt-dlp...[/]");
    }

    public static void DisplayMetadata(VideoMetadata metadata)
    {
        AnsiConsole.WriteLine();

        var table = new Table()
            .BorderColor(Color.Blue)
            .Border(TableBorder.Rounded)
            .AddColumn(new TableColumn("[bold blue]Field[/]").Width(12))
            .AddColumn(new TableColumn("[bold blue]Value[/]"));

        table.AddRow("Title", Markup.Escape(metadata.Title));
        table.AddRow("Uploader", Markup.Escape(metadata.Uploader));
        table.AddRow("Duration", FormatDuration(metadata.DurationSeconds));
        table.AddRow("Format", Markup.Escape(metadata.Format));

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
    }

    public static string AskForDestination()
    {
        while (true)
        {
            var raw = AnsiConsole.Ask<string>("[bold]Enter destination directory:[/]").Trim();

            if (string.IsNullOrEmpty(raw))
            {
                AnsiConsole.MarkupLine("[red]Path cannot be empty. Please try again.[/]");
                continue;
            }

            var path = Path.GetFullPath(raw);

            if (File.Exists(path))
            {
                AnsiConsole.MarkupLine("[red]That path is a file, not a directory. Please enter a directory path.[/]");
                continue;
            }

            if (Directory.Exists(path))
                return path;

            // Directory doesn't exist — offer to create it
            if (AnsiConsole.Confirm($"Directory [yellow]{Markup.Escape(path)}[/] does not exist. Create it?", defaultValue: true))
            {
                try
                {
                    Directory.CreateDirectory(path);
                    AnsiConsole.MarkupLine($"[green]Created:[/] {Markup.Escape(path)}");
                    return path;
                }
                catch (Exception ex)
                {
                    AnsiConsole.MarkupLine($"[red]Could not create directory: {Markup.Escape(ex.Message)}[/]");
                }
            }
        }
    }

    public static bool ConfirmDestination(string resolvedPath)
    {
        AnsiConsole.MarkupLine($"Destination: [green]{Markup.Escape(resolvedPath)}[/]");
        return AnsiConsole.Confirm("Proceed with this destination?", defaultValue: true);
    }

    public static async Task ShowDownloadProgressAsync(Func<Action<string>, Task<(bool, string)>> downloadTask,
        Action<bool, string> onComplete)
    {
        bool success = false;
        string error = string.Empty;

        await AnsiConsole.Progress()
            .AutoRefresh(true)
            .AutoClear(false)
            .HideCompleted(false)
            .Columns(
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
                new RemainingTimeColumn(),
                new SpinnerColumn())
            .StartAsync(async ctx =>
            {
                var task = ctx.AddTask("Downloading", maxValue: 100);

                (success, error) = await downloadTask(line =>
                {
                    if (ProgressParser.TryParse(line, out var pct, out var speed, out var eta))
                    {
                        task.Value = pct;
                        task.Description = string.IsNullOrEmpty(speed)
                            ? "Downloading"
                            : $"Downloading  [grey]{Markup.Escape(speed)} ETA {Markup.Escape(eta)}[/]";
                    }
                });

                task.Value = task.MaxValue;
            });

        onComplete(success, error);
    }

    public static void ShowError(string message)
    {
        AnsiConsole.MarkupLine($"[red]Error:[/] {Markup.Escape(message)}");
    }

    public static void ShowSuccess(string destination)
    {
        AnsiConsole.MarkupLine($"\n[bold green]Download complete![/] File saved to: [green]{Markup.Escape(destination)}[/]");
    }

    private static string FormatDuration(long? seconds)
    {
        if (seconds is null) return "Unknown";
        var ts = TimeSpan.FromSeconds(seconds.Value);
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }
}