using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Graph2TextFastKeywordIdentityTests : IDisposable
{
    private readonly IEdge owner;
    private readonly IEdge graph;

    public Graph2TextFastKeywordIdentityTests(BootstrapFixture fixture)
    {
        _ = fixture;
        owner = MinusZero.Instance.TempStore.Root.AddVertexAndReturnEdge(
            MinusZero.Instance.Empty, $"FastKeywordIdentity{Guid.NewGuid():N}");
        graph = owner.To.AddVertexAndReturnEdge(MinusZero.Instance.Empty, "Root");
    }

    public void Dispose() => owner.From.DeleteEdge(owner);

    [Fact]
    public void FirstMetaSelectsOnlyTheKeywordWithTheSameVertex()
    {
        IVertex meta = Define("SharedMeta");
        IVertex collision = Define("SharedMeta");
        IVertex wrong = Define("wrong-meta (?<value>)");
        wrong.AddVertex(collision, "(?<value>)");
        IVertex right = Define("right-meta (?<value>)");
        right.AddVertex(meta, "(?<value>)");
        IEdge payload = graph.To.AddVertexAndReturnEdge(meta, "payload");
        var processor = CreateProcessor(wrong, right);

        Assert.Empty(processor.MatchGraphs(payload, wrong, out _));
        Assert.Same(payload, Assert.Single(processor.MatchGraphs(payload, right, out _)));
        string text = processor.Process(graph, CodeRepresentationEnum.VertexAndManyLines);
        Assert.Contains("right-meta", text);
        Assert.DoesNotContain("wrong-meta", text);
    }

    [Fact]
    public void NestedPlaceholderFollowsExactMetaAcrossGraphChanges()
    {
        IVertex rootMeta = Define("RootMeta");
        IVertex nestedMeta = Define("NestedMeta");
        IVertex keyword = Define("nested-marker (?<value>)");
        keyword.AddVertex(rootMeta, "(?<root>)").AddVertex(nestedMeta, "(?<value>)");
        IEdge container = graph.To.AddVertexAndReturnEdge(rootMeta, "container");
        container.To.AddVertex(Define("NestedMeta"), "decoy");
        var processor = CreateProcessor(keyword);

        Assert.Null(processor.MatchGraphs(container, keyword, out _));
        IEdge first = container.To.AddVertexAndReturnEdge(nestedMeta, "original");
        Assert.Equal(new[] { container, first }, processor.MatchGraphs(container, keyword, out _));
        string line = KeywordLine(processor, "nested-marker");
        Assert.Contains("original", line);
        Assert.DoesNotContain("decoy", line);

        container.To.DeleteEdge(first);
        IEdge replacement = container.To.AddVertexAndReturnEdge(nestedMeta, "replacement");
        Assert.Equal(new[] { container, replacement }, processor.MatchGraphs(container, keyword, out _));
        line = KeywordLine(processor, "nested-marker");
        Assert.Contains("replacement", line);
        Assert.DoesNotContain("original", line);
        Assert.DoesNotContain("decoy", line);
    }

    [Fact]
    public void BacktrackingDiscardsTheEntirePartiallyMatchedBranch()
    {
        IVertex rootMeta = Define("RootMeta");
        IVertex branchMeta = Define("BranchMeta");
        IVertex childMeta = Define("ChildMeta");
        IVertex requiredMeta = Define("RequiredMeta");
        IVertex keyword = Define("branch");
        IVertex branch = keyword.AddVertex(rootMeta, "(?<root>)").AddVertex(branchMeta, "(?<branch>)");
        branch.AddVertex(childMeta, "(?<child>)");
        branch.AddVertex(requiredMeta, "(?<required>)");

        IEdge root = graph.To.AddVertexAndReturnEdge(rootMeta, "root");
        root.To.AddVertex(branchMeta, "incomplete").AddVertex(childMeta, "discard");
        IEdge complete = root.To.AddVertexAndReturnEdge(branchMeta, "complete");
        IEdge child = complete.To.AddVertexAndReturnEdge(childMeta, "keep");
        IEdge required = complete.To.AddVertexAndReturnEdge(requiredMeta, "required");

        Assert.Equal(new[] { root, complete, child, required },
            CreateProcessor().MatchGraphs(root, keyword, out _));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FixedLinkTargetsMatchByIdentityButLiteralsMatchByValue(bool anyMeta)
    {
        IVertex link = MinusZero.Instance.Root.Get(false, @"System\Meta\Base\Link");
        IVertex literalMeta = Define("LiteralMeta");
        IVertex wildcard = Define("(?<ANY>)");
        IVertex target = Define("SharedTarget");
        IVertex linkKeyword = Define("fixed link");
        linkKeyword.AddEdge(anyMeta ? wildcard : link, target);
        IEdge collision = graph.To.AddEdge(link, Define("SharedTarget"));
        IEdge exact = graph.To.AddEdge(link, target);
        var processor = CreateProcessor();

        Assert.Empty(processor.MatchGraphs(collision, linkKeyword, out _));
        Assert.Same(exact, Assert.Single(processor.MatchGraphs(exact, linkKeyword, out _)));

        IVertex literalKeyword = Define("literal");
        IVertex literal = literalKeyword.AddVertex(anyMeta ? wildcard : literalMeta, "value");
        IEdge different = graph.To.AddVertexAndReturnEdge(literalMeta, "other");
        IEdge same = graph.To.AddVertexAndReturnEdge(literalMeta, "value");
        Assert.NotSame(literal, same.To);
        Assert.Empty(processor.MatchGraphs(different, literalKeyword, out _));
        Assert.Same(same, Assert.Single(processor.MatchGraphs(same, literalKeyword, out _)));
    }

    [Fact]
    public void AnyMetaUsesExactIsTargetForMatchingAndGeneration()
    {
        IVertex any = Define("(?<ANY>)");
        IVertex type = Define("SharedType");
        IVertex wrong = Define("wrong-type");
        wrong.AddVertex(any, "(?<value>)").AddEdge(MinusZero.Instance.Is, Define("SharedType"));
        IVertex right = Define("right-type");
        right.AddVertex(any, "(?<value>)").AddEdge(MinusZero.Instance.Is, type);
        IEdge payload = graph.To.AddVertexAndReturnEdge(Define("DynamicMeta"), "payload");
        IEdge isType = payload.To.AddEdge(MinusZero.Instance.Is, type);
        var processor = CreateProcessor(wrong, right);

        Assert.Null(processor.MatchGraphs(payload, wrong, out _));
        Assert.Equal(new[] { payload, isType }, processor.MatchGraphs(payload, right, out _));
        string text = processor.Process(graph, CodeRepresentationEnum.VertexAndManyLines);
        Assert.Contains("right-type", text);
        Assert.DoesNotContain("wrong-type", text);
    }

    [Fact]
    public void ReuseClearsTheCaptureWithoutChangingEarlierMatchResults()
    {
        IVertex keyword = Define("capture");
        keyword.AddVertex(Define("(?<ANY>)"), "(?<ANY>)");
        IVertex other = Define("reject");
        other.AddVertex(Define("OtherMeta"), "(?<value>)");
        IEdge payload = graph.To.AddVertexAndReturnEdge(Define("Meta"), "captured");
        var processor = CreateProcessor();

        IList<IEdge> captured = processor.MatchGraphs(payload, keyword, out string value);
        Assert.Equal("captured", value);
        Assert.Empty(processor.MatchGraphs(payload, other, out string nextValue));
        Assert.Null(nextValue);
        Assert.Same(payload, Assert.Single(captured));
    }

    [Fact]
    public void ManyRootUsesOnlyItsOwnMetaAndKeepsSiblingOrder()
    {
        IVertex singleMeta = Define("SharedMeta");
        IVertex manyMeta = Define("SharedMeta");
        IVertex keyword = Define("many-root (?<single>) [(*(+, +)(?<many>)*)]");
        keyword.AddVertex(singleMeta, "(?<single>)");
        keyword.AddVertex(manyMeta, "(?<many>)").AddEdge(Define("$$KeywordManyRoot"), MinusZero.Instance.Empty);
        IEdge single = graph.To.AddVertexAndReturnEdge(singleMeta, "single-value");
        var processor = CreateProcessor(keyword);

        Assert.Same(single, Assert.Single(processor.MatchGraphs(single, keyword, out _)));
        IEdge first = graph.To.AddVertexAndReturnEdge(manyMeta, "many-one");
        IEdge second = graph.To.AddVertexAndReturnEdge(manyMeta, "many-two");
        Assert.Equal(new[] { single, first, second }, processor.MatchGraphs(single, keyword, out _));
        Assert.Matches("single-value.*many-one.*many-two", KeywordLine(processor, "many-root"));
    }

    private IVertex Define(string value) => owner.To.AddVertex(null, value);

    private string KeywordLine(Graph2TextProcessingFast processor, string marker)
    {
        string text = processor.Process(graph, CodeRepresentationEnum.VertexAndManyLines);
        Assert.False(string.IsNullOrWhiteSpace(text));
        return Assert.Single(text.Split('\n'), line => line.Contains(marker, StringComparison.Ordinal));
    }

    private Graph2TextProcessingFast CreateProcessor(params IVertex[] definitions)
    {
        IVertex defaults = MinusZero.Instance.DefaultFormalTextLanguage;
        if (definitions.Length == 0)
            return new Graph2TextProcessingFast(defaults);

        // Keep the default language intact while extending its keyword list.
        IVertex language = Define($"FastIdentityLanguage{Guid.NewGuid():N}");
        IEdge original = GraphUtil.GetQueryOutResult(defaults, "Keywords", null).FirstOrDefault;
        foreach (IEdge edge in defaults.OutEdgesRaw)
            if (!ReferenceEquals(edge, original))
                language.AddEdge(edge.Meta, edge.To);

        IVertex keywords = language.AddVertex(original.Meta, original.To.Value);
        EdgeQueryResult existing = GraphUtil.GetQueryOutResult(original.To, "$Keyword", null);
        foreach (IEdge edge in existing)
            keywords.AddEdge(edge.Meta, edge.To);
        foreach (IVertex definition in definitions)
            keywords.AddEdge(existing.FirstOrDefault.Meta, definition);

        return new Graph2TextProcessingFast(language);
    }
}
