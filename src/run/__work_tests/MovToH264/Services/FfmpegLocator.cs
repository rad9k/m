using System.IO;

namespace MovToH264.Services;

public sealed class FfmpegLocator
{
    public string? FfmpegPath { get; private set; }

    public string? FfprobePath { get; private set; }

    public bool TryLocate()
    {
        string? ffmpegPath = FindOnPath("ffmpeg.exe") ?? FindBesideExecutable("ffmpeg.exe");
        if (ffmpegPath == null)
            return false;

        return TryPairWithFfprobe(ffmpegPath);
    }

    public bool TryUseFfmpegExecutable(string ffmpegExecutablePath)
    {
        if (string.IsNullOrWhiteSpace(ffmpegExecutablePath) || !File.Exists(ffmpegExecutablePath))
            return false;

        return TryPairWithFfprobe(ffmpegExecutablePath);
    }

    private bool TryPairWithFfprobe(string ffmpegPath)
    {
        string? directory = Path.GetDirectoryName(ffmpegPath);
        string? ffprobePath = null;
        if (!string.IsNullOrEmpty(directory))
        {
            string besideProbe = Path.Combine(directory, "ffprobe.exe");
            if (File.Exists(besideProbe))
                ffprobePath = besideProbe;
        }

        ffprobePath ??= FindOnPath("ffprobe.exe") ?? FindBesideExecutable("ffprobe.exe");
        if (ffprobePath == null)
            return false;

        FfmpegPath = ffmpegPath;
        FfprobePath = ffprobePath;
        return true;
    }

    private static string? FindOnPath(string fileName)
    {
        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(pathEnv))
            return null;

        foreach (string directory in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate;
            try
            {
                candidate = Path.Combine(directory.Trim(), fileName);
            }
            catch (ArgumentException)
            {
                continue;
            }

            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    private static string? FindBesideExecutable(string fileName)
    {
        string candidate = Path.Combine(AppContext.BaseDirectory, fileName);
        if (File.Exists(candidate))
            return candidate;

        return null;
    }
}
