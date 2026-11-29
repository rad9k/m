using System.IO;
using System.Text.Json;

namespace MovToH264.Services;

public sealed class ConversionProgressStore
{
    public const string FileName = "mov-to-h264-progress.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string rootDirectory;
    private readonly string filePath;
    private readonly Dictionary<string, ConversionProgressEntry> entries;

    private ConversionProgressStore(string rootDirectory, string filePath, Dictionary<string, ConversionProgressEntry> entries)
    {
        this.rootDirectory = rootDirectory;
        this.filePath = filePath;
        this.entries = entries;
    }

    public static ConversionProgressStore Load(string rootDirectory)
    {
        string filePath = Path.Combine(rootDirectory, FileName);
        var entries = new Dictionary<string, ConversionProgressEntry>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(filePath))
            return new ConversionProgressStore(rootDirectory, filePath, entries);

        try
        {
            string json = File.ReadAllText(filePath);
            ConversionProgressFile? progressFile = JsonSerializer.Deserialize<ConversionProgressFile>(json, JsonOptions);
            if (progressFile?.Files == null)
                return new ConversionProgressStore(rootDirectory, filePath, entries);

            foreach (ConversionProgressEntry entry in progressFile.Files)
            {
                if (string.IsNullOrWhiteSpace(entry.Source))
                    continue;

                entries[NormalizeRelative(entry.Source)] = entry;
            }
        }
        catch (IOException)
        {
        }
        catch (JsonException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return new ConversionProgressStore(rootDirectory, filePath, entries);
    }

    public bool TryGet(string sourceFullPath, out ConversionProgressEntry entry)
    {
        return entries.TryGetValue(RelativeKey(sourceFullPath), out entry!);
    }

    public void MarkCompleted(string sourceFullPath, long sourceLength, long outputLength, double? durationSeconds)
    {
        string relativeSource = RelativeKey(sourceFullPath);
        entries[relativeSource] = new ConversionProgressEntry
        {
            Source = relativeSource,
            SourceLength = sourceLength,
            OutputLength = outputLength,
            DurationSeconds = durationSeconds,
            CompletedUtc = DateTime.UtcNow
        };

        try
        {
            Save();
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private void Save()
    {
        var progressFile = new ConversionProgressFile
        {
            Files = entries.Values.OrderBy(entry => entry.Source, StringComparer.OrdinalIgnoreCase).ToList()
        };
        string json = JsonSerializer.Serialize(progressFile, JsonOptions);
        string temporaryPath = filePath + ".tmp";
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, filePath, overwrite: true);
    }

    private string RelativeKey(string sourceFullPath)
    {
        return NormalizeRelative(Path.GetRelativePath(rootDirectory, sourceFullPath));
    }

    private static string NormalizeRelative(string relativePath)
    {
        return relativePath.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
    }
}

public sealed class ConversionProgressFile
{
    public List<ConversionProgressEntry> Files { get; set; } = new();
}

public sealed class ConversionProgressEntry
{
    public string Source { get; set; } = "";

    public long SourceLength { get; set; }

    public long OutputLength { get; set; }

    public double? DurationSeconds { get; set; }

    public DateTime CompletedUtc { get; set; }
}
