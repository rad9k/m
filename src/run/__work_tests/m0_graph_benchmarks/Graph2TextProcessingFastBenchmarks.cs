using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using m0;
using m0.ZeroCode;
using m0_graph_test_support;

namespace m0_graph_benchmarks;

[MemoryDiagnoser]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[SimpleJob(RuntimeMoniker.Net10_0, launchCount: 1, warmupCount: 2, iterationCount: 3, invocationCount: 1)]
public class Graph2TextProcessingFastBenchmarks
{
    [ParamsAllValues]
    public Graph2TextSample Sample { get; set; }

    private Graph2TextFastSamples data = null!;
    private Graph2TextProcessing original = null!;
    private Graph2TextProcessingFast fast = null!;

    [GlobalSetup]
    public void Setup()
    {
        if (!MinusZero.Instance.IsInitialized)
        {
            MinusZero.Instance.DoLog = false;
            MinusZero.Instance.SetUserInteraction(new NoOpUserInteraction());
            MinusZero.Instance.Initialize();
        }

        data = Graph2TextFastSamples.Load(Sample);
        if (data.ParserDiagnostic != null)
            Console.WriteLine(data.ParserDiagnostic);
        original = new Graph2TextProcessing(data.Language);
        fast = new Graph2TextProcessingFast(data.Language);

        // Prime both instances on the same parsed graph, outside the measured calls.
        string expected = OriginalWarm();
        if (string.IsNullOrWhiteSpace(expected))
            throw new InvalidOperationException($"{Sample}: missing generator output.");
        Graph2TextFastComparison.Verify(Sample, expected, FastWarm());
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Warm")]
    public string OriginalWarm() => original.Process(data.Root, data.Mode);

    [Benchmark, BenchmarkCategory("Warm")]
    public string FastWarm() => fast.Process(data.Root, data.Mode);

    [Benchmark(Baseline = true), BenchmarkCategory("NewInstance")]
    public string OriginalNewInstance() =>
        new Graph2TextProcessing(data.Language).Process(data.Root, data.Mode);

    [Benchmark, BenchmarkCategory("NewInstance")]
    public string FastNewInstance() =>
        new Graph2TextProcessingFast(data.Language).Process(data.Root, data.Mode);
}
