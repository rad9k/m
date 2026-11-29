using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace MovToH264.Services;

public sealed class MovToH264Converter
{
    private readonly string ffmpegPath;
    private readonly string ffprobePath;

    public MovToH264Converter(string ffmpegPath, string ffprobePath)
    {
        this.ffmpegPath = ffmpegPath;
        this.ffprobePath = ffprobePath;
    }

    public async Task ConvertAsync(
        string inputPath,
        string outputPath,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        double? durationSeconds = await ProbeDurationSecondsAsync(inputPath, cancellationToken);
        // The temporary name must end with .mp4. FFmpeg picks the muxer from the extension,
        // and a ".partial" suffix is rejected as "Error opening output files: Invalid argument".
        string temporaryOutputPath = OutputPaths.PartialPathFor(outputPath);

        var startInfo = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        startInfo.ArgumentList.Add("-hide_banner");
        startInfo.ArgumentList.Add("-y");
        startInfo.ArgumentList.Add("-i");
        startInfo.ArgumentList.Add(inputPath);
        startInfo.ArgumentList.Add("-map");
        startInfo.ArgumentList.Add("0:v:0");
        startInfo.ArgumentList.Add("-map");
        startInfo.ArgumentList.Add("0:a:0?");
        startInfo.ArgumentList.Add("-c:v");
        startInfo.ArgumentList.Add("libx264");
        startInfo.ArgumentList.Add("-preset");
        startInfo.ArgumentList.Add("medium");
        startInfo.ArgumentList.Add("-crf");
        startInfo.ArgumentList.Add("20");
        startInfo.ArgumentList.Add("-c:a");
        startInfo.ArgumentList.Add("aac");
        startInfo.ArgumentList.Add("-b:a");
        startInfo.ArgumentList.Add("192k");
        startInfo.ArgumentList.Add("-movflags");
        startInfo.ArgumentList.Add("+faststart");
        startInfo.ArgumentList.Add("-progress");
        startInfo.ArgumentList.Add("pipe:1");
        startInfo.ArgumentList.Add("-nostats");
        startInfo.ArgumentList.Add("-f");
        startInfo.ArgumentList.Add("mp4");
        startInfo.ArgumentList.Add(temporaryOutputPath);

        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
            throw new InvalidOperationException("Nie udało się uruchomić ffmpeg.");

        Task<string> stderrTask = ReadStderrTailAsync(process.StandardError);
        using CancellationTokenRegistration killRegistration = cancellationToken.Register(() => KillProcess(process));

        try
        {
            while (true)
            {
                string? line = await process.StandardOutput.ReadLineAsync(cancellationToken);
                if (line == null)
                    break;

                UpdateProgressFromLine(line, durationSeconds, progress);
            }

            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            KillProcess(process);
            await DrainStderrAsync(stderrTask);
            DeleteIfExists(temporaryOutputPath);
            throw;
        }

        string stderrTail = await stderrTask;
        if (cancellationToken.IsCancellationRequested)
        {
            DeleteIfExists(temporaryOutputPath);
            throw new OperationCanceledException(cancellationToken);
        }

        if (process.ExitCode != 0)
        {
            DeleteIfExists(temporaryOutputPath);
            throw new InvalidOperationException(BuildErrorMessage(stderrTail));
        }

        try
        {
            File.Move(temporaryOutputPath, outputPath, overwrite: true);
        }
        catch (Exception exception)
        {
            throw new IOException(
                $"Nie udało się zapisać {outputPath}. Plik tymczasowy został: {temporaryOutputPath}. {exception.Message}",
                exception);
        }

        progress?.Report(100);
    }

    private async Task<double?> ProbeDurationSecondsAsync(string inputPath, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = ffprobePath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        startInfo.ArgumentList.Add("-v");
        startInfo.ArgumentList.Add("error");
        startInfo.ArgumentList.Add("-show_entries");
        startInfo.ArgumentList.Add("format=duration");
        startInfo.ArgumentList.Add("-of");
        startInfo.ArgumentList.Add("default=noprint_wrappers=1:nokey=1");
        startInfo.ArgumentList.Add(inputPath);

        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
            return null;

        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stderrTask = process.StandardError.ReadToEndAsync();
        using CancellationTokenRegistration killRegistration = cancellationToken.Register(() => KillProcess(process));

        try
        {
            string stdout = await stdoutTask;
            await process.WaitForExitAsync(cancellationToken);
            await stderrTask;

            if (process.ExitCode != 0)
                return null;

            if (double.TryParse(stdout.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double duration) && duration > 0)
                return duration;
        }
        catch (OperationCanceledException)
        {
            KillProcess(process);
            await DrainStderrAsync(stderrTask);
            throw;
        }

        return null;
    }

    private static void UpdateProgressFromLine(string line, double? durationSeconds, IProgress<double>? progress)
    {
        if (durationSeconds is not > 0)
            return;

        if (!TryParseEncodedSeconds(line, out double encodedSeconds))
            return;

        double fraction = encodedSeconds / durationSeconds.Value;
        double percent = Math.Clamp(fraction * 100d, 0d, 99d);
        progress?.Report(percent);
    }

    private static bool TryParseEncodedSeconds(string line, out double seconds)
    {
        const string clockPrefix = "out_time=";
        if (line.StartsWith(clockPrefix, StringComparison.Ordinal))
        {
            string value = line.Substring(clockPrefix.Length).Trim();
            if (TimeSpan.TryParseExact(value, @"hh\:mm\:ss\.FFFFFF", CultureInfo.InvariantCulture, out TimeSpan clock)
                || TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out clock))
            {
                seconds = clock.TotalSeconds;
                return seconds >= 0;
            }
        }

        const string microsecondPrefix = "out_time_ms=";
        if (line.StartsWith(microsecondPrefix, StringComparison.Ordinal)
            && long.TryParse(line.AsSpan(microsecondPrefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out long microseconds))
        {
            // FFmpeg writes microseconds into out_time_ms.
            seconds = microseconds / 1_000_000d;
            return seconds >= 0;
        }

        seconds = 0;
        return false;
    }

    private static async Task<string> ReadStderrTailAsync(StreamReader reader)
    {
        var tail = new StringBuilder();
        while (true)
        {
            string? line = await reader.ReadLineAsync();
            if (line == null)
                break;

            tail.AppendLine(line);
            if (tail.Length > 8000)
                tail.Remove(0, tail.Length - 4000);
        }

        return tail.ToString();
    }

    private static async Task DrainStderrAsync(Task<string> stderrTask)
    {
        try
        {
            await stderrTask;
        }
        catch (Exception)
        {
            // The process was killed. Stderr may close with an error.
        }
    }

    private static string BuildErrorMessage(string stderrTail)
    {
        string[] lines = stderrTail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (int index = lines.Length - 1; index >= 0; index--)
        {
            string line = lines[index].Trim();
            if (line.Contains("Error", StringComparison.OrdinalIgnoreCase) || line.Contains("Invalid", StringComparison.OrdinalIgnoreCase))
                return TrimStatus(line);
        }

        if (lines.Length > 0)
            return TrimStatus(lines[^1].Trim());

        return "Konwersja nie powiodła się.";
    }

    private static string TrimStatus(string message)
    {
        const int maxLength = 180;
        if (message.Length <= maxLength)
            return message;

        return message.Substring(0, maxLength - 1) + "…";
    }

    private static void KillProcess(Process process)
    {
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
        }
        catch (System.ComponentModel.Win32Exception)
        {
        }
    }

    private static void DeleteIfExists(string path)
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
                return;
            }
            catch (IOException) when (attempt < 4)
            {
                Thread.Sleep(100);
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
        }
    }
}
