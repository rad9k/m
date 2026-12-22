using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroCode.Helpers;
using m0.ZeroTypes;
using m0_graph_benchmarks;

Text2GraphInputs.Initialize();
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var runtime = MinusZero.Instance;
var language = runtime.DefaultFormalTextLanguage;
var watch = Stopwatch.StartNew();
var dict = DictionariesForText2GraphProcessingFast.Get(language);
Console.WriteLine($"Fast index lookup (after bootstrap): {watch.Elapsed.TotalMilliseconds:F3} ms");
if (args.Contains("grammar"))
{
    foreach (var p in dict.Patterns.Values)
    {
        var info = dict.Info[p.Vertex];
        Console.WriteLine($"{string.Join(',', GraphUtil.GetQueryOut(p.Vertex, "$$KeywordGroup", null).Select(e => e.To.Value))} | " +
            $"{p.Text.Replace("\r\n", "\\n")} | {info.LocalRootKeywordsGroup} {(info.NonSelfRecursiveParameters ? "stop" : "")}");
    }
    return;
}

// Run each launch in a fresh process, alternating the order of the warm pair.
// No string queries go through EasyVertex's cache in the timed section.
var fast = new Text2GraphProcessingFast(language);
var compiled = new Text2GraphProcessingCompiled(language);
long bytes = GC.GetAllocatedBytesForCurrentThread();
watch.Restart();
var program = compiled.Prepare();
watch.Stop();
double prepareMs = watch.Elapsed.TotalMilliseconds;
Console.WriteLine($"Prepare total={watch.Elapsed.TotalMilliseconds:F3} ms index={program.IndexMilliseconds:F3} ms " +
    $"IL={program.EmitMilliseconds:F3} ms bytes={GC.GetAllocatedBytesForCurrentThread() - bytes}");
if (args.Contains("jit"))
{
    watch.Restart();
    foreach (var body in program.Bodies)
        if (body != null) RuntimeHelpers.PrepareDelegate(body);
    foreach (var group in program.Groups)
    {
        if (group.Normal != null) RuntimeHelpers.PrepareDelegate(group.Normal);
        if (group.Local != null) RuntimeHelpers.PrepareDelegate(group.Local);
    }
    watch.Stop();
    Console.WriteLine($"Explicit delegate preparation={watch.Elapsed.TotalMilliseconds:F3} ms");
    prepareMs += watch.Elapsed.TotalMilliseconds;
}
var samples = Enum.GetNames<Text2GraphSample>().Prepend("Query");
if (args.Any(samples.Contains)) samples = samples.Where(args.Contains);
foreach (var sample in samples)
{
    var mode = CodeRepresentationEnum.LinearizedManyLines;
    string text;
    if (sample == "Query")
    {
        mode = CodeRepresentationEnum.VertexAndManyLines;
        text = @"event:\Edge:{Meta:Scale}";
    }
    else if (sample == "Synthetic") text = Text2GraphInputs.Synthetic();
    else if (sample.StartsWith("OnlineRetail", StringComparison.Ordinal))
    {
        using var reader = new StringReader(Text2GraphInputs.ReadStore(Enum.Parse<Text2GraphSample>(sample)));
        var processing = runtime.Root.Get(false, reader.ReadLine());
        mode = CodeRepresentationEnumHelper.GetEnum(GraphUtil.GetQueryOutFirst(processing, "LanguageParameterSecond", null));
        if (GraphUtil.GetQueryOutFirst(processing, "LanguageParameterFirst", null) != language)
            throw new InvalidDataException("Unexpected language.");
        text = reader.ReadToEnd();
    }
    else text = File.ReadAllText(Text2GraphInputs.SourcePath("from_generator", $"{sample}.txt"));

    (double Time, long Allocated) Run(bool useCompiled, Text2GraphParserMetrics? metrics)
    {
        var edge = runtime.CreateTempEdge();
        long before = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        IEdge replacement;
        var errors = useCompiled ? compiled.Process(edge, text, mode, out replacement, metrics)
            : metrics == null ? fast.Process(edge, text, mode, out replacement)
            : new Text2GraphSessionFast(dict) { Metrics = metrics }.Process(edge, text, mode, out replacement);
        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        if (errors == null) throw new InvalidDataException($"No result for {sample}");
        Text2GraphInputs.CheckErrors(errors, default);
        if (useCompiled && compiled.LastRuleInvocations == 0) throw new InvalidOperationException("No IL executed.");
        if (sample == "Query")
        {
            if (!GraphUtil.ExistQueryOut(edge.To, "$Is", null)) throw new InvalidDataException("Missing expression");
        }
        else
            Text2GraphInputs.ValidateRoot(replacement?.To ?? edge.To, Enum.Parse<Text2GraphSample>(sample));
        return (ms, allocated);
    }

    static double Ms(long ticks) => 1000.0 * ticks / Stopwatch.Frequency;
    if (args.Contains("profile"))
    {
        bool useCompiled = !args.Contains("fast");
        Run(useCompiled, null);
        for (int i = 0; i < 3; i++)
        {
            var m = new Text2GraphParserMetrics();
            var run = Run(useCompiled, m);
            Console.WriteLine($"{sample} {(useCompiled ? "IL" : "Fast")} ms={run.Time:F2} bytes={run.Allocated} " +
                $"match={Ms(m.RecognitionTicks):F2} emit={Ms(m.BuildTicks - m.RecognitionTicks):F2} " +
                $"links={Ms(m.LinksTicks):F2} lookup={Ms(m.LookupTicks):F2}/{m.Lookups} " +
                $"imports={Ms(m.ImportTicks):F2}/{m.Imports}+{m.ImportCacheHits} " +
                $"deferred={Ms(m.DeferredTicks):F2} order={Ms(m.OrderTicks):F2}/{m.ReorderedEdges} replace={Ms(m.ReplaceTicks):F2}");
        }
        continue;
    }
    int repeats = sample == "Query" ? 101 : 3;
    var order = args.Contains("reverse") ? new[] { true, false } : new[] { false, true };
    var first = order.ToDictionary(comp => comp, comp => Run(comp, null));
    var warm = order.ToDictionary(comp => comp, _ => new List<(double Time, long Allocated)>());
    for (int i = 0; i < repeats; i++)
        foreach (bool comp in order) warm[comp].Add(Run(comp, null));
    var median = warm.ToDictionary(pair => pair.Key, pair => pair.Value.Select(r => r.Time).Order().ElementAt(repeats / 2));
    foreach (bool comp in order)
    {
        var counters = new Text2GraphParserMetrics();
        Run(comp, counters);
        double med = median[comp];
        long alloc = warm[comp].Select(r => r.Allocated).Order().ElementAt(repeats / 2);
        Console.WriteLine($"{sample} {(comp ? "IL" : "Fast")} firstMs={first[comp].Time:F4} ms={med:F4} bytes={alloc} " +
            $"lines={counters.Lines} tries={counters.Attempts} params={counters.ParameterCalls} hits={counters.MemoHits} " +
            $"matchMs={1000.0 * counters.RecognitionTicks / Stopwatch.Frequency:F4} matchBytes={counters.RecognitionBytes}");
    }
    double savings = median[false] - median[true];
    double extra = prepareMs + first[true].Time - first[false].Time;
    double breakEven = savings > 0 ? 1 + Math.Max(0, Math.Ceiling(extra / savings)) : double.PositiveInfinity;
    Console.WriteLine($"{sample} speedup={median[false] / median[true]:F2} breakEven={breakEven}");
}
