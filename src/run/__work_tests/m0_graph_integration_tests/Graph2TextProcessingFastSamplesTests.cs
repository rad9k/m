using System.Security.Cryptography;
using System.Text;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;
using m0_graph_test_support;
using Xunit.Abstractions;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Graph2TextProcessingFastSamplesTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(Graph2TextSample.ChordProgressionGenerator)]
    [InlineData(Graph2TextSample.HarmonyMelodyTimeGenerator)]
    [InlineData(Graph2TextSample.SimpleTransformer)]
    [InlineData(Graph2TextSample.OnlineRetail)]
    [InlineData(Graph2TextSample.PerformanceWorkload)]
    public void MatchesOriginalAndChecksRoundTrip(Graph2TextSample sample)
    {
        var data = Graph2TextFastSamples.Load(sample);
        if (data.ParserDiagnostic != null)
            output.WriteLine(data.ParserDiagnostic);
        AssertStructure(data);
        var original = new Graph2TextProcessing(data.Language);
        var fast = new Graph2TextProcessingFast(data.Language);
        string expected = original.Process(data.Root, data.Mode);
        Assert.False(string.IsNullOrWhiteSpace(expected));
        string actual = fast.Process(data.Root, data.Mode);
        Assert.NotNull(actual);
        Assert.Equal(actual, fast.Process(data.Root, data.Mode));
        if (sample == Graph2TextSample.PerformanceWorkload)
            Assert.Equal("C816C556F868A28172DBBA3BFF8758CA44E6CA74060A1F0C4D6ED338DF114EC7",
                Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(actual))));

        Graph2TextFastSamples reparsed = data.Reparse(actual);
        AssertStructure(reparsed);
        if (sample == Graph2TextSample.OnlineRetail)
        {
            var originalLinks = LocalLinks(data.Root.To);
            Assert.NotEmpty(originalLinks);
            Assert.Equal(originalLinks, LocalLinks(reparsed.Root.To));
        }
        string roundTrip = fast.Process(reparsed.Root, data.Mode);
        if (roundTrip != actual)
            foreach (var (before, after) in actual.Split("\r\n").Zip(roundTrip.Split("\r\n"))
                .Where(p => p.First != p.Second).Distinct().Take(10))
                output.WriteLine($"Round-trip: {before} => {after}");
        Assert.Equal(actual, roundTrip);
        Graph2TextFastComparison.Verify(sample, expected, actual);
        if (sample != Graph2TextSample.OnlineRetail)
            Assert.Equal(original.Process(reparsed.Root, data.Mode), roundTrip);
    }

    // Give each owned vertex a structural address independent of generator path syntax.
    // A link must lead to the right instance even when multiple UX items have equal names.
    private static string[] LocalLinks(IVertex root)
    {
        var addresses = new Dictionary<IVertex, string>(ReferenceEqualityComparer.Instance) { [root] = "" };
        var pending = new Queue<IVertex>();
        var links = new List<IEdge>();
        pending.Enqueue(root);
        while (pending.TryDequeue(out var parent))
        {
            var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (IEdge edge in parent.OutEdgesRaw)
            {
                if (!ZeroCodeUtil.FilterEdgeForGraph2TextProcessing(edge) || edge.To == m0.MinusZero.Instance.Empty)
                    continue;
                if (VertexOperations.IsLink_OldVersion(edge))
                {
                    links.Add(edge);
                    continue;
                }
                string segment = $"{edge.Meta.Value}:{edge.To.Value}";
                int index = occurrences[segment] = occurrences.GetValueOrDefault(segment) + 1;
                if (addresses.TryAdd(edge.To, $"{addresses[parent]}/{segment}[{index}]"))
                    pending.Enqueue(edge.To);
            }
        }
        return links.Where(edge => addresses.ContainsKey(edge.To))
            .Select(edge => $"{addresses[edge.From]} --{edge.Meta.Value}--> {addresses[edge.To]}")
            .Order(StringComparer.Ordinal).ToArray();
    }

    private static void AssertStructure(Graph2TextFastSamples data)
    {
        IVertex root = data.Root.To;
        Assert.Null(GraphUtil.GetQueryOutFirst(root, "$ParseArtefacts", null));
        Assert.Null(GraphUtil.GetQueryOutFirst(root, "$ParseRoot", null));
        if (data.Sample == Graph2TextSample.PerformanceWorkload)
        {
            Assert.Equal("code", root.Value);
            Assert.Equal(ZeroCodePerformanceWorkload.ProgramNames.Length, root.OutEdgesRaw.Count);
            foreach (string program in ZeroCodePerformanceWorkload.ProgramNames)
                Assert.NotEmpty(Child(root, null, program).OutEdgesRaw);
            return;
        }

        if (data.Sample == Graph2TextSample.OnlineRetail)
        {
            Assert.Equal(CodeRepresentationEnum.VertexAndManyLines, data.Mode);
            // Structure and Component metadata are unresolved under the test bootstrap.
            IVertex system = Child(root, null, "OnlineRetail");
            IVertex model = Child(system, null, "OnlineRetailModel");
            IVertex payment = Child(model, "Class", "PaymentMethod");
            foreach (string name in new[] { "CardPaymentMethod", "PayPalPaymentMethod" })
                Assert.Same(payment, Child(Child(model, "Class", name), "$Inherits", "PaymentMethod"));
            Assert.NotEmpty(Child(system, null, "BackendService").OutEdgesRaw);
            Assert.NotEmpty(Child(system, "UXContainer", "OnlineRetail").OutEdgesRaw);
            return;
        }

        Assert.Equal(CodeRepresentationEnum.LinearizedManyLines, data.Mode);
        Assert.Equal("STORE", root.Value);
        Assert.Equal(2, GraphUtil.GetQueryOutCount(root, "$ImportDirectMeta", null));
        IVertex generator = Child(root, "Class", data.Sample.ToString());
        Child(generator, "Association", "Output");
        string method = data.Sample == Graph2TextSample.ChordProgressionGenerator ? "run" : "Process";
        Assert.True(Child(generator, "Method", method).OutEdgesRaw.Count > 1);
    }

    private static IVertex Child(IVertex parent, string? meta, string name)
    {
        IVertex child = GraphUtil.GetQueryOutFirst(parent, meta, name);
        Assert.True(child != null, $"{parent.Value}: missing {meta}:{name}");
        return child;
    }
}
