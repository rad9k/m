using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using m0;
using m0.Foundation;
using m0_graph_test_support;

namespace m0_graph_benchmarks;

[MemoryDiagnoser]
[SimpleJob(
    RuntimeMoniker.Net10_0,
    launchCount: 1,
    warmupCount: 5,
    iterationCount: 10)]
[IterationTime(250)]
public class Graph2TextKeywordIdentityBenchmarks
{
    private const string SharedMetaValue = "SharedMeta";

    private IVertex testRoot = null!;
    private IVertex expectedMeta = null!;
    private Dictionary<IVertex, List<IVertex>>
        identityIndex = null!;
    private Dictionary<string, List<KeywordCandidate>>
        stringIndex = null!;

    [Params(1, 16, 256)]
    public int SameValueKeywordCount { get; set; }

    [GlobalSetup]
    public void GlobalSetup()
    {
        if (!MinusZero.Instance.IsInitialized)
        {
            MinusZero.Instance.DoLog = false;
            MinusZero.Instance.SetUserInteraction(
                new NoOpUserInteraction());
            MinusZero.Instance.Initialize();
        }

        testRoot = MinusZero.Instance.TempStore.Root.AddVertex(
            MinusZero.Instance.Empty,
            $"KeywordIdentityBenchmark-{Guid.NewGuid():N}");
        identityIndex =
            new Dictionary<IVertex, List<IVertex>>(
                ReferenceEqualityComparer.Instance);
        stringIndex =
            new Dictionary<string, List<KeywordCandidate>>(
                StringComparer.Ordinal);
        List<KeywordCandidate> sameValueCandidates =
            new List<KeywordCandidate>(
                SameValueKeywordCount);
        stringIndex.Add(
            SharedMetaValue,
            sameValueCandidates);

        for (int index = 0;
            index < SameValueKeywordCount;
            index++)
        {
            IVertex meta =
                testRoot.AddVertex(
                    null,
                    SharedMetaValue);
            IVertex definition =
                testRoot.AddVertex(
                    null,
                    "keyword-" + index);
            identityIndex.Add(
                meta,
                new List<IVertex> { definition });
            sameValueCandidates.Add(
                new KeywordCandidate(
                    meta,
                    definition));

            if (index == SameValueKeywordCount - 1)
                expectedMeta = meta;
        }
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        IVertex tempRoot =
            MinusZero.Instance.TempStore.Root;

        foreach (IEdge edge in
            tempRoot.OutEdgesRaw.ToList())
            if (ReferenceEquals(
                edge.To,
                testRoot))
                tempRoot.DeleteEdge(edge);
    }

    [Benchmark(Baseline = true)]
    public IVertex ReferenceIdentityIndex()
    {
        return identityIndex[expectedMeta][0];
    }

    [Benchmark]
    public IVertex StringIndexThenReferenceFilter()
    {
        List<KeywordCandidate> candidates =
            stringIndex[SharedMetaValue];

        for (int index = 0;
            index < candidates.Count;
            index++)
            if (ReferenceEquals(
                candidates[index].FirstMeta,
                expectedMeta))
                return candidates[index].Definition;

        return null!;
    }

    private readonly struct KeywordCandidate
    {
        public KeywordCandidate(
            IVertex firstMeta,
            IVertex definition)
        {
            FirstMeta = firstMeta;
            Definition = definition;
        }

        public IVertex FirstMeta { get; }
        public IVertex Definition { get; }
    }
}
