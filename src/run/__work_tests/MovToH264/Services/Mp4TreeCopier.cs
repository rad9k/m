using System.IO;

namespace MovToH264.Services;

public readonly record struct Mp4CopyProgress(int Completed, int Total, string FileName);

public static class Mp4TreeCopier
{
    public const string OutputDirectoryName = "_out";

    public static async Task<Mp4CopyResult> CopyAsync(
        string sourceRoot,
        string destinationParent,
        IProgress<Mp4CopyProgress>? progress,
        CancellationToken cancellationToken)
    {
        string outputRoot = Path.Combine(destinationParent, OutputDirectoryName);
        Directory.CreateDirectory(outputRoot);

        var directories = new List<string>();
        var files = new List<Mp4CopyItem>();
        Collect(sourceRoot, sourceRoot, outputRoot, directories, files);

        foreach (string relativeDirectory in directories)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Directory.CreateDirectory(Path.Combine(outputRoot, relativeDirectory));
        }

        int copiedFileCount = 0;
        int failedFileCount = 0;
        for (int index = 0; index < files.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Mp4CopyItem item = files[index];
            progress?.Report(new Mp4CopyProgress(index, files.Count, item.FileName));
            try
            {
                string? targetDirectory = Path.GetDirectoryName(item.TargetPath);
                if (!string.IsNullOrEmpty(targetDirectory))
                    Directory.CreateDirectory(targetDirectory);

                await Task.Run(() => File.Copy(item.SourcePath, item.TargetPath, overwrite: true), cancellationToken);
                copiedFileCount++;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (IOException)
            {
                failedFileCount++;
            }
            catch (UnauthorizedAccessException)
            {
                failedFileCount++;
            }
        }

        return new Mp4CopyResult(outputRoot, copiedFileCount, failedFileCount, files.Count);
    }

    private static void Collect(
        string sourceRoot,
        string currentDirectory,
        string outputRoot,
        List<string> directories,
        List<Mp4CopyItem> files)
    {
        if (IsSameOrSubPath(currentDirectory, outputRoot))
            return;

        string relativeDirectory = Path.GetRelativePath(sourceRoot, currentDirectory);
        if (!string.Equals(relativeDirectory, ".", StringComparison.Ordinal))
            directories.Add(relativeDirectory);

        IEnumerable<string> movieFiles;
        IEnumerable<string> subdirectories;
        try
        {
            movieFiles = Directory.EnumerateFiles(currentDirectory, "*.mp4").ToList();
            subdirectories = Directory.EnumerateDirectories(currentDirectory).ToList();
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }
        catch (IOException)
        {
            return;
        }

        foreach (string movieFile in movieFiles)
        {
            if (movieFile.EndsWith(".partial.mp4", StringComparison.OrdinalIgnoreCase))
                continue;

            string relativeFile = Path.GetRelativePath(sourceRoot, movieFile);
            files.Add(new Mp4CopyItem(movieFile, Path.Combine(outputRoot, relativeFile), Path.GetFileName(movieFile)));
        }

        foreach (string subdirectory in subdirectories)
            Collect(sourceRoot, subdirectory, outputRoot, directories, files);
    }

    private static bool IsSameOrSubPath(string path, string parent)
    {
        string fullPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string fullParent = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (fullPath.Equals(fullParent, StringComparison.OrdinalIgnoreCase))
            return true;

        return fullPath.StartsWith(fullParent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private readonly record struct Mp4CopyItem(string SourcePath, string TargetPath, string FileName);
}

public readonly record struct Mp4CopyResult(string OutputRoot, int CopiedFileCount, int FailedFileCount, int TotalFileCount);
