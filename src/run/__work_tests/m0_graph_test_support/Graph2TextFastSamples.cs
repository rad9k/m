using System.Text;
using m0;
using m0.FormalTextLanguage;
using m0.Foundation;
using m0.Graph;
using m0.ZeroTypes;

namespace m0_graph_test_support;

public enum Graph2TextSample
{
    ChordProgressionGenerator,
    HarmonyMelodyTimeGenerator,
    SimpleTransformer,
    OnlineRetail,
    PerformanceWorkload,
    LargeSynthetic
}

public sealed class Graph2TextFastSamples
{
    private readonly IVertex? processing;

    public Graph2TextSample Sample { get; }
    public IEdge Root { get; }
    public IVertex Language { get; }
    public CodeRepresentationEnum Mode { get; }
    public string? ParserDiagnostic { get; }

    private Graph2TextFastSamples(
        Graph2TextSample sample, string source, IVertex? processing = null, bool allowLegacyInherits = false)
    {
        Sample = sample;
        this.processing = processing;
        var engine = MinusZero.Instance;
        IEdge CreateDestination() => engine.TempStore.Root
            .AddVertex(engine.Empty, $"Graph2Text-{sample}-{Guid.NewGuid():N}")
            .AddVertexAndReturnEdge(engine.Empty, "Source");
        IEdge destination = CreateDestination();
        IVertex errors;
        IEdge parsed;
        if (processing == null)
        {
            Language = engine.DefaultFormalTextLanguage;
            // Match the existing Graph2TextGenerateBenchmarks workload representation.
            Mode = sample == Graph2TextSample.PerformanceWorkload
                ? CodeRepresentationEnum.VertexAndManyLines
                : CodeRepresentationEnum.LinearizedManyLines;
            errors = engine.DefaultFormalTextParser.Parse(
                destination, source, CodeRepresentationEnum.LinearizedManyLines, out parsed);
        }
        else
        {
            Language = GraphUtil.GetQueryOutFirst(processing, "LanguageParameterFirst", null)
                ?? throw new InvalidDataException($"{sample}: missing language.");
            Mode = CodeRepresentationEnumHelper.GetEnum(
                GraphUtil.GetQueryOutFirst(processing, "LanguageParameterSecond", null)
                ?? throw new InvalidDataException($"{sample}: missing representation."));
            errors = ZeroCodeProcessingHelper.Parse(processing, destination, source, out parsed);
            if (allowLegacyInherits && errors != null && errors.Any() &&
                TryExpandLegacyInherits(errors, source, out string expanded))
            {
                ParserDiagnostic = DescribeErrors(sample, errors) +
                    " (expanded inherits on file lines 43 and 52 in memory)";
                destination = CreateDestination();
                errors = ZeroCodeProcessingHelper.Parse(processing, destination, expanded, out parsed);
            }
            // VertexAndManyLines populates the supplied vertex in place, like TextStore.Load.
            parsed ??= destination;
        }

        if (errors == null)
            throw new InvalidDataException($"{sample}: parser returned no result.");
        if (errors.Any())
            throw new InvalidDataException(DescribeErrors(sample, errors));
        if (parsed?.To == null || parsed.To.OutEdgesRaw.Count == 0)
            throw new InvalidDataException($"{sample}: parser returned an empty graph.");
        Root = parsed;
    }

    private static string ErrorField(IEdge error, string name) =>
        GraphUtil.GetStringValueOrNull(GraphUtil.GetQueryOutFirst(error.To, name, null));

    private static string DescribeErrors(Graph2TextSample sample, IVertex errors) =>
        $"{sample}: " + string.Join(Environment.NewLine, errors.Select(error =>
            $"Parser line {ErrorField(error, "Where")}: {ErrorField(error, "What")}"));

    private static bool TryExpandLegacyInherits(IVertex errors, string body, out string expanded)
    {
        // Only the two known legacy declarations may be rewritten, never generated output.
        // Parser indices are zero-based and exclude the file header.
        expanded = body;
        if (!errors.Select(error => ErrorField(error, "Where")).SequenceEqual(["41", "50"]) ||
            !errors.All(error => ErrorField(error, "What") == "SYNTAX ERROR"))
            return false;

        const string target = @"@OnlineRetail\OnlineRetailModel\PaymentMethod";
        const string declaration = "\t\t\t\tinherits " + target;
        string[] lines = body.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length <= 50 || lines[41] != declaration || lines[50] != declaration)
            return false;
        lines[41] = lines[50] = $"\t\t\t\t<@$Inherits :: {target}>";
        expanded = string.Join("\r\n", lines);
        return true;
    }

    public static Graph2TextFastSamples Load(Graph2TextSample sample)
    {
        switch (sample)
        {
            case Graph2TextSample.PerformanceWorkload:
                return new(sample, ZeroCodePerformanceWorkload.Source);
            case Graph2TextSample.LargeSynthetic:
                return new(sample, BuildLargeSource());
            case Graph2TextSample.OnlineRetail:
                using (var reader = File.OpenText(FindSample(
                    Path.Combine("m0_desktop", "_bin", "Examples", "OnlineRetail.m0t"))))
                {
                    string? header = reader.ReadLine();
                    if (string.IsNullOrEmpty(header))
                        header = @"System\FormalTextLanguage\ZeroCode_VertexAndManyLines";
                    IVertex processing = MinusZero.Instance.Root.Get(false, header)
                        ?? throw new InvalidDataException($"Unknown language processing: {header}");
                    return new(sample, reader.ReadToEnd(), processing, allowLegacyInherits: true);
                }
            default:
                return new(sample, File.ReadAllText(FindSample(
                    Path.Combine("from_generator", $"{sample}.txt"))));
        }
    }

    public Graph2TextFastSamples Reparse(string generated) =>
        new(Sample, generated, processing);

    private static string FindSample(string relativePath)
    {
        foreach (string start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
            for (DirectoryInfo? directory = new(start); directory != null; directory = directory.Parent)
            {
                string path = Path.Combine(directory.FullName, relativePath);
                if (File.Exists(path))
                    return path;
            }

        throw new FileNotFoundException($"Cannot locate {relativePath} above the application or working directory.");
    }

    private static string BuildLargeSource()
    {
        var source = new StringBuilder("\"Synthetic\"");
        for (int i = 0; i < 256; i++)
        {
            source.Append($"\r\n\tclass \"Item{i}\"")
                .Append("\r\n\t\tattribute \"Name\" @String")
                .Append("\r\n\t\tattribute \"Quantity\" @Integer")
                .Append("\r\n\t\tmethod \"Increase\" (@Integer \"amount\")")
                .Append("\r\n\t\t\tif amount > \"0\"")
                .Append("\r\n\t\t\t\tQuantity = Quantity + amount")
                .Append("\r\n\t\tmethod \"GetQuantity\" @Integer()")
                .Append("\r\n\t\t\treturn Quantity");
        }
        return source.ToString();
    }
}
