using System.Globalization;
using System.IO;

namespace MovToH264.Services;

public static class MovieFileText
{
    private static readonly CultureInfo PolishCulture = CultureInfo.GetCultureInfo("pl-PL");

    public static string FormatDuration(TimeSpan? duration)
    {
        if (duration == null)
            return "—";

        int totalSeconds = (int)Math.Round(duration.Value.TotalSeconds);
        if (totalSeconds < 0)
            totalSeconds = 0;

        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;
        if (hours > 0)
            return $"{hours}:{minutes:00}:{seconds:00}";

        return $"{minutes}:{seconds:00}";
    }

    public static string FormatSourceSize(long? bytes)
    {
        return "źródło " + FormatMegabytes(bytes);
    }

    public static string FormatOutputSize(long? bytes)
    {
        return "wynik " + FormatMegabytes(bytes);
    }

    public static long? TryGetFileLength(string path)
    {
        try
        {
            if (!File.Exists(path))
                return null;

            return new FileInfo(path).Length;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string FormatMegabytes(long? bytes)
    {
        if (bytes == null)
            return "—";

        double megabytes = bytes.Value / (1024d * 1024d);
        return megabytes.ToString("0.0", PolishCulture) + " MB";
    }
}
