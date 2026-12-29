using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroCode.Helpers;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphSelfMetaReparseTests
{
    private static IVertex Language => MinusZero.Instance.DefaultFormalTextLanguage;

    [Theory]
    [InlineData("original")]
    [InlineData("fast")]
    [InlineData("compiled")]
    public void ReparsingBaseKeepsLocalMetaVertices(string parser)
    {
        IVertex meta = MinusZero.Instance.Root.Get(false, @"System\Meta");
        IEdge edge = GraphUtil.GetQueryOutFirstEdge(meta, null, "Base");
        Assert.NotNull(edge);

        ParseGenerated(parser, edge);

        IVertex vertex = RawChild(edge.To, "Vertex");
        IVertex inherits = RawChild(vertex, "$Inherits");
        IVertex edgeTargetMeta = RawChild(vertex, "$EdgeTarget");
        IEdge edgeTarget = inherits.OutEdgesRaw.First(e => GraphUtil.GetStringValue(e.Meta) == "$EdgeTarget");
        IVertex link = RawChild(edge.To, "Link");

        Assert.Same(edgeTargetMeta, edgeTarget.Meta);
        Assert.Same(vertex, edgeTarget.To);
        Assert.Contains(link.OutEdgesRaw, e => GraphUtil.GetStringValue(e.Meta) == "$IsLink");
        AssertNoDanglingEndpoints(edge.To);
        Assert.DoesNotContain(
            "LINK NOT FOUND",
            MinusZero.Instance.DefaultFormalTextGenerator.Generate(
                edge,
                CodeRepresentationEnum.VertexAndManyLines));
    }

    [Theory]
    [InlineData("original")]
    [InlineData("fast")]
    [InlineData("compiled")]
    public void ReparsingZeroUmlKeepsLocalEdgeTargetsAndPackageLinks(string parser)
    {
        IVertex meta = MinusZero.Instance.Root.Get(false, @"System\Meta");
        IEdge edge = GraphUtil.GetQueryOutFirstEdge(meta, null, "ZeroUML");
        Assert.NotNull(edge);

        ParseGenerated(parser, edge);

        IVertex stateMachine = RawChild(edge.To, "StateMachine");
        IVertex state = RawChild(stateMachine, "State");
        IVertex transition = RawChild(state, "Transition");
        IEdge transitionTarget = transition.OutEdgesRaw.First(e => GraphUtil.GetStringValue(e.Meta) == "$EdgeTarget");
        Assert.Same(state, transitionTarget.To);

        IVertex package = RawChild(edge.To, "Package");
        Assert.Contains(
            package.OutEdgesRaw,
            outgoing => GraphUtil.GetStringValue(outgoing.To) == "Package" ||
                GraphUtil.GetStringValue(outgoing.Meta) == "Package");

        IVertex baseVertex = MinusZero.Instance.Root.Get(false, @"System\Meta\Base");
        IVertex baseInherits = RawChild(RawChild(baseVertex, "Vertex"), "$Inherits");
        Assert.Contains(
            baseInherits.OutEdgesRaw,
            outgoing => GraphUtil.GetStringValue(outgoing.Meta) == "$EdgeTarget");

        AssertNoDanglingEndpoints(edge.To);
        Assert.DoesNotContain(
            "LINK NOT FOUND",
            MinusZero.Instance.DefaultFormalTextGenerator.Generate(
                edge,
                CodeRepresentationEnum.VertexAndManyLines));
    }

    [Theory]
    [InlineData("original")]
    [InlineData("fast")]
    [InlineData("compiled")]
    public void IsolatedImportedMetaPackageReparsesOntoItsOwnDefinitions(string parser)
    {
        var runtime = MinusZero.Instance;
        IVertex empty = runtime.Empty;
        IEdge host = runtime.TempStore.Root.AddVertexAndReturnEdge(empty, "SelfMetaPkg");
        IVertex package = host.To;
        const string text =
            "\"SelfMetaPkg\"\n" +
            "\t\"$PkgEdgeTarget\"\n" +
            "\t\"PkgVertex\"\n" +
            "\t\t\"$Inherits\"\n" +
            "\t\t\t<@$PkgEdgeTarget :: @PkgVertex>\n" +
            "\t\"PkgLink\"\n" +
            "\t\t<@$IsLink :: @$Empty>";

        Parse(parser, host, text);
        IVertex firstEdgeTargetMeta = RawChild(package, "$PkgEdgeTarget");

        var fastDictionaries = DictionariesForText2GraphProcessingFast.Get(Language);
        var originalDictionaries = DictionariesForFormalTextLanguageFactory.Get(Language);
        IEdge fastImportEdge = fastDictionaries.importDirectMetaList.AddEdge(empty, package);
        IEdge originalImportEdge = originalDictionaries.importDirectMetaList.AddEdge(empty, package);
        try
        {
            Parse(parser, host, text);

            IVertex parsedVertex = RawChild(package, "PkgVertex");
            IVertex parsedInherits = RawChild(parsedVertex, "$Inherits");
            IVertex parsedEdgeTargetMeta = RawChild(package, "$PkgEdgeTarget");
            IEdge parsedEdgeTarget = parsedInherits.OutEdgesRaw.First(e => GraphUtil.GetStringValue(e.Meta) == "$PkgEdgeTarget");

            Assert.Same(parsedEdgeTargetMeta, parsedEdgeTarget.Meta);
            Assert.Same(parsedVertex, parsedEdgeTarget.To);
            Assert.NotSame(firstEdgeTargetMeta, parsedEdgeTarget.Meta);
            AssertNoDanglingEndpoints(package, package);
            Assert.DoesNotContain(
                "LINK NOT FOUND",
                MinusZero.Instance.DefaultFormalTextGenerator.Generate(
                    host,
                    CodeRepresentationEnum.VertexAndManyLines));
        }
        finally
        {
            fastDictionaries.importDirectMetaList.DeleteEdge(fastImportEdge);
            originalDictionaries.importDirectMetaList.DeleteEdge(originalImportEdge);
            host.From.DeleteEdge(host);
        }
    }

    private static void ParseGenerated(string parser, IEdge edge)
    {
        string text = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
            edge,
            CodeRepresentationEnum.VertexAndManyLines);
        Parse(parser, edge, text);
    }

    private static void Parse(string parser, IEdge edge, string text)
    {
        IVertex errors = parser switch
        {
            "original" => new Text2GraphProcessing(Language)
                .Process(edge, text, CodeRepresentationEnum.VertexAndManyLines, out _),
            "fast" => new Text2GraphProcessingFast(Language)
                .Process(edge, text, CodeRepresentationEnum.VertexAndManyLines, out _),
            _ => new Text2GraphProcessingCompiled(Language)
                .Process(edge, text, CodeRepresentationEnum.VertexAndManyLines, out _)
        };

        Assert.NotNull(errors);
        Assert.Empty(errors.OutEdgesRaw);
    }

    private static IVertex RawChild(IVertex parent, string value)
    {
        Assert.NotNull(parent);
        IEdge? match = parent.OutEdgesRaw.FirstOrDefault(e => GraphUtil.GetStringValue(e.To) == value);
        Assert.True(
            match != null,
            "Missing child " + value + " under " + GraphUtil.GetStringValue(parent) +
            " children=" + string.Join(",", parent.OutEdgesRaw.Select(e => GraphUtil.GetStringValue(e.To))));
        return match.To;
    }

    private static void AssertNoDanglingEndpoints(IVertex root, IVertex? extraRoot = null)
    {
        var reachable = new HashSet<IVertex>(
            GraphUtil.GetSubGraphWithoutLinksAsList(MinusZero.Instance.Root),
            ReferenceEqualityComparer.Instance);
        if (extraRoot != null)
            foreach (IVertex vertex in GraphUtil.GetSubGraphWithoutLinksAsList(extraRoot))
                reachable.Add(vertex);
        var pending = new Stack<IVertex>();
        var seen = new HashSet<IVertex>(ReferenceEqualityComparer.Instance);
        pending.Push(root);

        while (pending.Count > 0)
        {
            IVertex current = pending.Pop();
            if (current == null || !seen.Add(current) || current.OutEdgesRaw == null)
                continue;

            foreach (IEdge edge in current.OutEdgesRaw)
            {
                Assert.True(
                    edge.Meta == null ||
                    edge.Meta == MinusZero.Instance.Empty ||
                    reachable.Contains(edge.Meta),
                    "Dangling meta " + GraphUtil.GetStringValue(edge.Meta) +
                    " from " + GraphUtil.GetStringValue(edge.From));
                Assert.True(
                    edge.To == null ||
                    edge.To == MinusZero.Instance.Empty ||
                    reachable.Contains(edge.To),
                    "Dangling target " + GraphUtil.GetStringValue(edge.To) +
                    " from " + GraphUtil.GetStringValue(edge.From));

                if (edge.To != null && !VertexOperations.IsLink(edge))
                    pending.Push(edge.To);
            }
        }
    }
}
