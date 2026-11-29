using System.IO;

namespace MovToH264.Services;

public static class OutputPaths
{
    public static string PartialPathFor(string outputPath)
    {
        string? directory = Path.GetDirectoryName(outputPath);
        string partialName = Path.GetFileNameWithoutExtension(outputPath) + ".partial.mp4";
        return Path.Combine(directory ?? string.Empty, partialName);
    }
}
