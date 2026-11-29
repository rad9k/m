using System.IO;
using MovToH264.Models;

namespace MovToH264.Services;

public static class MovFileScanner
{
    public static FolderNode? Scan(string rootDirectory)
    {
        return BuildFolder(rootDirectory, isRoot: true);
    }

    public static List<MovieFileNode> CollectFiles(FolderNode root)
    {
        var files = new List<MovieFileNode>();
        CollectFiles(root, files);
        return files;
    }

    private static void CollectFiles(FolderNode folder, List<MovieFileNode> files)
    {
        foreach (var child in folder.Children)
        {
            if (child is MovieFileNode movieFile)
                files.Add(movieFile);
            else if (child is FolderNode nestedFolder)
                CollectFiles(nestedFolder, files);
        }
    }

    private static FolderNode? BuildFolder(string directoryPath, bool isRoot)
    {
        string folderName = Path.GetFileName(directoryPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.IsNullOrEmpty(folderName) || isRoot)
            folderName = directoryPath;

        var folder = new FolderNode(folderName, directoryPath);

        IEnumerable<string> subdirectories;
        IEnumerable<string> movieFiles;
        try
        {
            subdirectories = Directory.EnumerateDirectories(directoryPath)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToList();
            movieFiles = Directory.EnumerateFiles(directoryPath, "*.mov")
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (UnauthorizedAccessException) when (!isRoot)
        {
            return null;
        }
        catch (IOException) when (!isRoot)
        {
            return null;
        }

        foreach (string subdirectory in subdirectories)
        {
            FolderNode? child = BuildFolder(subdirectory, isRoot: false);
            if (child != null)
                folder.Children.Add(child);
        }

        foreach (string movieFile in movieFiles)
        {
            string outputPath = Path.ChangeExtension(movieFile, ".mp4");
            TimeSpan? duration = MovDurationReader.TryRead(movieFile, out TimeSpan parsedDuration)
                ? parsedDuration
                : null;
            folder.Children.Add(new MovieFileNode(
                Path.GetFileName(movieFile),
                movieFile,
                outputPath,
                duration,
                MovieFileText.FormatDuration(duration),
                MovieFileText.FormatSourceSize(MovieFileText.TryGetFileLength(movieFile)),
                MovieFileText.FormatOutputSize(MovieFileText.TryGetFileLength(outputPath))));
        }

        if (folder.Children.Count == 0)
            return null;

        TimeSpan? totalDuration = SumDuration(folder);
        folder.SetTotalDuration(totalDuration, "suma " + MovieFileText.FormatDuration(totalDuration));
        return folder;
    }

    private static TimeSpan? SumDuration(FolderNode folder)
    {
        TimeSpan total = TimeSpan.Zero;
        bool hasDuration = false;
        foreach (TreeNode child in folder.Children)
        {
            TimeSpan? childDuration = child switch
            {
                MovieFileNode movieFile => movieFile.Duration,
                FolderNode nestedFolder => nestedFolder.TotalDuration,
                _ => null
            };

            if (childDuration == null)
                continue;

            total += childDuration.Value;
            hasDuration = true;
        }

        if (!hasDuration)
            return null;

        return total;
    }
}
