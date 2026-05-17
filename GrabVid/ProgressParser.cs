using System.Text.RegularExpressions;

namespace GrabVid;

internal static partial class ProgressParser
{
    // Required: matches any [download] X.X% line
    [GeneratedRegex(@"\[download\]\s+([\d.]+)%", RegexOptions.IgnoreCase)]
    private static partial Regex PercentRegex();

    // Optional: extracts speed and ETA when present
    [GeneratedRegex(@"\bat\s+(.+?)\s+ETA\s+(\S+)", RegexOptions.IgnoreCase)]
    private static partial Regex SpeedEtaRegex();

    public static bool TryParse(string line, out double percent, out string speed, out string eta)
    {
        percent = 0;
        speed = string.Empty;
        eta = string.Empty;

        var pctMatch = PercentRegex().Match(line);
        if (!pctMatch.Success)
            return false;

        if (!double.TryParse(pctMatch.Groups[1].Value,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out percent))
            return false;

        var seMatch = SpeedEtaRegex().Match(line);
        if (seMatch.Success)
        {
            speed = seMatch.Groups[1].Value;
            eta = seMatch.Groups[2].Value;
        }

        return true;
    }
}