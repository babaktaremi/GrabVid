using System.Diagnostics;
using System.Net.Http;
using System.Runtime.InteropServices;

namespace GrabVid;

internal sealed class YtDlpService
{
    private string _ytDlpCommand = "yt-dlp";

    public bool CheckInstalled()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _ytDlpCommand,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("--version");

            using var p = Process.Start(psi);
            p?.WaitForExit();
            return p?.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> InstallAsync(Action<string> onOutput)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return await InstallWindowsAsync(onOutput);

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX) && IsCommandAvailable("brew"))
            return await RunInstallCommandAsync("brew", "install", "yt-dlp", onOutput);

        return await RunInstallCommandAsync("pip3", "install", "yt-dlp", onOutput);
    }

    private static async Task<bool> InstallWindowsAsync(Action<string> onOutput)
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GrabVid");
        Directory.CreateDirectory(dir);

        var exePath = Path.Combine(dir, "yt-dlp.exe");
        onOutput("Downloading yt-dlp.exe from GitHub releases...");

        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.Add("User-Agent", "GrabVid-Installer");
            var bytes = await http.GetByteArrayAsync(
                "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe");
            await File.WriteAllBytesAsync(exePath, bytes);
        }
        catch (Exception ex)
        {
            onOutput($"Download failed: {ex.Message}");
            return false;
        }

        var currentPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        Environment.SetEnvironmentVariable("PATH", dir + Path.PathSeparator + currentPath);

        onOutput("yt-dlp.exe downloaded and added to PATH for this session.");
        onOutput("Restart your terminal for permanent PATH persistence.");
        return true;
    }

    private static async Task<bool> RunInstallCommandAsync(
        string cmd, string arg1, string arg2, Action<string> onOutput)
    {
        using var p = new Process();
        p.StartInfo = new ProcessStartInfo
        {
            FileName = cmd,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        p.StartInfo.ArgumentList.Add(arg1);
        p.StartInfo.ArgumentList.Add(arg2);

        p.OutputDataReceived += (_, e) => { if (e.Data != null) onOutput(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) onOutput(e.Data); };

        try
        {
            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            await p.WaitForExitAsync();
            return p.ExitCode == 0;
        }
        catch (Exception ex)
        {
            onOutput($"Error running {cmd}: {ex.Message}");
            return false;
        }
    }

    private static bool IsCommandAvailable(string cmd)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = cmd,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("--version");

            using var p = Process.Start(psi);
            p?.WaitForExit();
            return p?.ExitCode == 0;
        }
        catch { return false; }
    }

    public async Task<(bool success, string json, string error)> FetchMetadataAsync(string url, string? cookieFilePath = null)
    {
        using var p = new Process();
        p.StartInfo = new ProcessStartInfo
        {
            FileName = _ytDlpCommand,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        p.StartInfo.ArgumentList.Add("--dump-json");
        if (!string.IsNullOrEmpty(cookieFilePath))
        {
            p.StartInfo.ArgumentList.Add("--cookies");
            p.StartInfo.ArgumentList.Add(cookieFilePath);
        }
        p.StartInfo.ArgumentList.Add(url);

        try
        {
            p.Start();
            var json = await p.StandardOutput.ReadToEndAsync();
            var err = await p.StandardError.ReadToEndAsync();
            await p.WaitForExitAsync();
            return p.ExitCode == 0 ? (true, json, string.Empty) : (false, string.Empty, err);
        }
        catch (Exception ex)
        {
            return (false, string.Empty, ex.Message);
        }
    }

    public async Task<(bool success, string error)> ValidateUrlAsync(string url,string? cookieFilePath=null)
    {
        using var p = new Process();
        p.StartInfo = new ProcessStartInfo
        {
            FileName = _ytDlpCommand,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        p.StartInfo.ArgumentList.Add("--simulate");

        if (!string.IsNullOrWhiteSpace(cookieFilePath))
        {
            p.StartInfo.ArgumentList.Add("--cookies");
            p.StartInfo.ArgumentList.Add(cookieFilePath);
        }
        
        p.StartInfo.ArgumentList.Add(url);

        try
        {
            p.Start();
            var err = await p.StandardError.ReadToEndAsync();
            await p.WaitForExitAsync();
            return p.ExitCode == 0 ? (true, string.Empty) : (false, err.Trim());
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool success, string error)> DownloadAsync(
        string url, string destination, Action<string> onOutputLine, string? cookieFilePath = null)
    {
        using var p = new Process();
        p.StartInfo = new ProcessStartInfo
        {
            FileName = _ytDlpCommand,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        p.StartInfo.ArgumentList.Add("--paths");
        p.StartInfo.ArgumentList.Add(destination);
        p.StartInfo.ArgumentList.Add("--progress");
        p.StartInfo.ArgumentList.Add("--newline");
        if (!string.IsNullOrEmpty(cookieFilePath))
        {
            p.StartInfo.ArgumentList.Add("--cookies");
            p.StartInfo.ArgumentList.Add(cookieFilePath);
        }
        p.StartInfo.ArgumentList.Add(url);

        try
        {
            p.Start();

            // Drain stderr in background to prevent the process from blocking
            var stderrTask = p.StandardError.ReadToEndAsync();

            // Read stdout line by line — yt-dlp streams progress here with --progress --newline
            string? line;
            while ((line = await p.StandardOutput.ReadLineAsync()) != null)
                onOutputLine(line);

            var errorText = await stderrTask;
            await p.WaitForExitAsync();

            return p.ExitCode == 0 ? (true, string.Empty) : (false, errorText.Trim());
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}   