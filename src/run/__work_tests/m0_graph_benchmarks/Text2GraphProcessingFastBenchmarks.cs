using System.Runtime.CompilerServices;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using m0;
using m0.Foundation;
using m0.Graph;
using m0.Store.FileSystem;
using m0.Store.Text;
using m0.ZeroCode;
using m0.ZeroTypes;
using m0_graph_test_support;

namespace m0_graph_benchmarks;

public enum Text2GraphSample
{
    ChordProgressionGenerator,
    HarmonyMelodyTimeGenerator,
    SimpleTransformer,
    OnlineRetail,
    OnlineRetailDB,
    Synthetic
}

// From src/run: dotnet run -c Release --project __work_tests/m0_graph_benchmarks -- -f "*Text2Graph*"
// One invocation per worker: the engine retains stores, transaction data and deferred links.
// Repeat with fresh launches, not additional iterations or an in-process toolchain.
[DryJob]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class Text2GraphProcessingFastBenchmarks
{
    [ParamsAllValues]
    public Text2GraphSample Sample { get; set; }

    private IVertex language = null!;
    private CodeRepresentationEnum mode;
    private string source = null!;
    private IEdge destination = null!;
    private IEdge? replacement;
    private IVertex? errors;

    [GlobalSetup(Targets = new[] { nameof(OriginalCold), nameof(FastCold) })]
    public void Setup()
    {
        Text2GraphInputs.Initialize();
        var engine = MinusZero.Instance;
        if (Sample is Text2GraphSample.OnlineRetail or Text2GraphSample.OnlineRetailDB)
        {
            using var reader = new StringReader(Text2GraphInputs.ReadStore(Sample));
            string header = reader.ReadLine() ?? throw new InvalidDataException($"{Sample}: missing header.");
            IVertex processing = engine.Root.Get(false, header)
                ?? throw new InvalidDataException($"{Sample}: unknown processing '{header}'.");
            language = GraphUtil.GetQueryOutFirst(processing, "LanguageParameterFirst", null)
                ?? throw new InvalidDataException($"{Sample}: missing language.");
            mode = CodeRepresentationEnumHelper.GetEnum(
                GraphUtil.GetQueryOutFirst(processing, "LanguageParameterSecond", null)
                ?? throw new InvalidDataException($"{Sample}: missing representation."));
            source = reader.ReadToEnd();
        }
        else
        {
            language = engine.DefaultFormalTextLanguage;
            mode = CodeRepresentationEnum.LinearizedManyLines;
            source = Sample == Text2GraphSample.Synthetic
                ? Text2GraphInputs.Synthetic()
                : File.ReadAllText(Text2GraphInputs.SourcePath("from_generator", $"{Sample}.txt"));
        }

        destination = engine.CreateTempEdge();
    }

    [GlobalSetup(Target = nameof(OriginalWarm))]
    public void SetupOriginalWarm()
    {
        Setup();
        OriginalWarm();
        PrepareSecondParse();
    }

    [GlobalSetup(Target = nameof(FastWarm))]
    public void SetupFastWarm()
    {
        Setup();
        FastWarm();
        PrepareSecondParse();
    }

    private void PrepareSecondParse()
    {
        Validate();
        destination = MinusZero.Instance.CreateTempEdge();
        replacement = null;
        errors = null;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Cold")]
    public void OriginalCold() =>
        errors = new Text2GraphProcessing(language).Process(destination, source, mode, out replacement);

    [Benchmark, BenchmarkCategory("Cold")]
    public void FastCold() =>
        errors = new Text2GraphProcessingFast(language).Process(destination, source, mode, out replacement);

    [Benchmark(Baseline = true), BenchmarkCategory("Warm")]
    public void OriginalWarm() => OriginalCold();

    [Benchmark, BenchmarkCategory("Warm")]
    public void FastWarm() => FastCold();

    [IterationCleanup]
    public void Validate()
    {
        if (errors == null)
            throw new InvalidDataException($"{Sample}: parser returned null.");
        Text2GraphInputs.CheckErrors(errors, Sample);

        // VertexAndManyLines populates the supplied vertex; linearized input replaces the edge.
        IVertex? root = mode == CodeRepresentationEnum.VertexAndManyLines ? destination.To : replacement?.To;
        Text2GraphInputs.ValidateRoot(root, Sample);
    }
}

// Run this case before and after changing ZeroCodeEngine. Both files use the live TextStore path.
[DryJob]
public class Text2GraphLinkedStoreBenchmarks
{
    private readonly string examples = Path.Combine(AppContext.BaseDirectory, "Examples");
    private readonly List<string> copies = new();
    private bool createdDirectory;
    private IVertex modelRoot = null!;
    private IVertex databaseRoot = null!;

    [GlobalSetup]
    public void Setup()
    {
        createdDirectory = !Directory.Exists(examples);
        Directory.CreateDirectory(examples);
        try
        {
            foreach (var sample in new[] { Text2GraphSample.OnlineRetail, Text2GraphSample.OnlineRetailDB })
            {
                string path = Path.Combine(examples, $"{sample}.m0t");
                using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
                copies.Add(path);
                using var writer = new StreamWriter(stream);
                writer.Write(Text2GraphInputs.ReadStore(sample));
            }
            Text2GraphInputs.Initialize();
        }
        catch
        {
            Cleanup();
            throw;
        }
    }

    [Benchmark]
    public void LoadLinkedTextStores()
    {
        modelRoot = Load(copies[0]);
        databaseRoot = Load(copies[1]);
    }

    private static IVertex Load(string path)
    {
        IVertex file = FileSystemUtil.GetFileSystemVertex(path)
            ?? throw new FileNotFoundException(path);
        return GraphUtil.GetQueryOutFirst(file, "$Store", null)
            ?? throw new InvalidDataException($"No TextStore root for {path}.");
    }

    [IterationCleanup]
    public void Validate()
    {
        if (modelRoot.Store is not TextStore || databaseRoot.Store is not TextStore)
            throw new InvalidDataException("Expected two TextStores.");
        IVertex system = Text2GraphInputs.ValidateRoot(modelRoot, Text2GraphSample.OnlineRetail);
        IVertex database = Text2GraphInputs.ValidateRoot(databaseRoot, Text2GraphSample.OnlineRetailDB);
        IVertex model = Text2GraphInputs.Child(system, "OnlineRetailModel");
        IVertex shopType = Text2GraphInputs.Child(model, "Shop");
        IVertex maintenance = Text2GraphInputs.Child(Text2GraphInputs.Child(system, "BackendService"), "Maintenance");
        if (!ReferenceEquals(GraphUtil.GetQueryOutFirstEdge(database, null, "MyShop")?.Meta, shopType) ||
            !ReferenceEquals(GraphUtil.GetQueryOutFirst(maintenance, "$ImportDirectMeta", "OnlineRetailDB"), database))
            throw new InvalidDataException("OnlineRetail and OnlineRetailDB did not link in both directions.");
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (string copy in copies)
            File.Delete(copy);
        if (createdDirectory && Directory.Exists(examples))
            Directory.Delete(examples);
    }
}

internal static class Text2GraphInputs
{
    internal static void Initialize()
    {
        var engine = MinusZero.Instance;
        if (engine.IsInitialized)
            return;
        engine.DoLog = false;
        engine.SetUserInteraction(new NoOpUserInteraction());
        engine.Initialize();
    }

    internal static string SourcePath(string directory, string name, [CallerFilePath] string caller = "") =>
        Path.Combine(Path.GetDirectoryName(caller)!, "..", "..", directory, name);

    internal static string ReadStore(Text2GraphSample sample)
    {
        string file = File.ReadAllText(SourcePath(Path.Combine("m0_desktop", "_bin", "Examples"), $"{sample}.m0t"));
        // The benchmark bootstrap lacks the desktop shorthand for these links.
        // Keep the actual headers and use the same explicit edges for both parsers and TextStore.
        const string payment = @"@OnlineRetail\OnlineRetailModel\PaymentMethod";
        const string state = @"@Start:\Examples\'OnlineRetail.m0t'\$Store:\OnlineRetail\OnlineRetailModel\OrderState\PaymentCompleted";
        return sample == Text2GraphSample.OnlineRetail
            ? file.Replace("\t\t\t\tinherits " + payment, "\t\t\t\t<@$Inherits :: " + payment + ">")
            : file.Replace("\t\t\t\t\tstate " + state, "\t\t\t\t\t<@State :: " + state + ">");
    }

    internal static string Synthetic()
    {
        var text = new StringBuilder("\"Synthetic\"");
        for (int i = 0; i < 128; i++)
            text.Append($"\r\n\tclass \"Item{i}\"")
                .Append("\r\n\t\tattribute \"Quantity\" @Integer")
                .Append("\r\n\t\tmethod \"Increase\" (@Integer \"amount\")")
                .Append("\r\n\t\t\tif amount > \"0\"")
                .Append("\r\n\t\t\t\tQuantity = Quantity + amount");
        return text.ToString();
    }

    internal static void CheckErrors(IVertex errors, Text2GraphSample sample)
    {
        if (errors.OutEdgesRaw.Count == 0)
            return;
        IVertex first = errors.OutEdgesRaw[0].To;
        string Field(string name) => GraphUtil.GetStringValueOrNull(GraphUtil.GetQueryOutFirst(first, name, null));
        throw new InvalidDataException($"{sample}: parser line {Field("Where")}: {Field("What")}");
    }

    internal static IVertex ValidateRoot(IVertex? root, Text2GraphSample sample)
    {
        if (root == null || root.OutEdgesRaw.Count == 0)
            throw new InvalidDataException($"{sample}: empty parse.");
        IVertex? artefacts = GraphUtil.GetQueryOutFirst(root, "$ParseArtefacts", null);
        if (artefacts != null)
            CheckErrors(artefacts, sample);
        if (artefacts != null || GraphUtil.GetQueryOutFirst(root, "$ParseRoot", null) != null)
            throw new InvalidDataException($"{sample}: empty or incomplete parse.");
        return Child(root, sample == Text2GraphSample.Synthetic ? "Item127" : sample.ToString());
    }

    internal static IVertex Child(IVertex parent, string name) =>
        GraphUtil.GetQueryOutFirst(parent, null, name)
        ?? throw new InvalidDataException($"Missing child '{name}'.");
}
