using System.IO;
using MovToH264.Models;

namespace MovToH264.Services;

public static class ConversionResume
{
    public static void Apply(string rootDirectory, IReadOnlyList<MovieFileNode> files)
    {
        ConversionProgressStore store = ConversionProgressStore.Load(rootDirectory);
        foreach (MovieFileNode file in files)
        {
            if (!IsFinishedOutput(file, store))
            {
                if (HasPartialOrOutput(file))
                    file.Status = "Niepełny";

                continue;
            }

            file.IsFinished = true;
            file.Progress = 100;
            file.Status = "Gotowe";
            DeletePartialIfExists(file.OutputPath);
        }
    }

    private static bool IsFinishedOutput(MovieFileNode file, ConversionProgressStore store)
    {
        long? outputLength = MovieFileText.TryGetFileLength(file.OutputPath);
        if (outputLength is not > 0)
            return false;

        if (!MovDurationReader.TryReadComplete(file.OutputPath, out TimeSpan outputDuration))
            return false;

        if (!DurationsMatch(file.Duration, outputDuration))
            return false;

        long? sourceLength = MovieFileText.TryGetFileLength(file.FullPath);
        if (store.TryGet(file.FullPath, out ConversionProgressEntry entry))
        {
            if (sourceLength != entry.SourceLength || outputLength != entry.OutputLength)
                return false;
        }

        return true;
    }

    private static bool DurationsMatch(TimeSpan? sourceDuration, TimeSpan outputDuration)
    {
        if (sourceDuration == null)
            return true;

        return outputDuration.TotalSeconds + 1.5 >= sourceDuration.Value.TotalSeconds;
    }

    private static bool HasPartialOrOutput(MovieFileNode file)
    {
        if (File.Exists(OutputPaths.PartialPathFor(file.OutputPath)))
            return true;

        return MovieFileText.TryGetFileLength(file.OutputPath) is > 0;
    }

    private static void DeletePartialIfExists(string outputPath)
    {
        try
        {
            string partialPath = OutputPaths.PartialPathFor(outputPath);
            if (File.Exists(partialPath))
                File.Delete(partialPath);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
