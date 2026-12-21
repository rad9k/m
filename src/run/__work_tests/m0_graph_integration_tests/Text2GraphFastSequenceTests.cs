using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphFastSequenceTests : IDisposable
{
    private static IVertex Language => MinusZero.Instance.DefaultFormalTextLanguage;
    private static IVertex Empty => MinusZero.Instance.Empty;
    private readonly IVertex next = GraphUtil.GetQueryOutFirst(Language, "NextAtomEdge", null);
    private readonly IEdge root = MinusZero.Instance.TempStore.Root.AddVertexAndReturnEdge(Empty, "Block");
    private readonly Text2GraphProcessingFast parser = new(Language);

    public void Dispose() => root.From.DeleteEdge(root);

    private IVertex Successor(IVertex parent)
    {
        IEdge edge = Assert.Single(GraphUtil.GetQueryOut(parent, "Next", null));
        Assert.Same(next, edge.Meta);
        return edge.To;
    }

    private void Parse(string text)
    {
        var errors = parser.Process(root, text, CodeRepresentationEnum.VertexAndManyLines, out var replacement);
        Assert.NotNull(errors);
        Assert.Empty(errors);
        Assert.Null(replacement);
    }

    [Fact]
    public void IndependentSequencesAcrossNestedBodiesAndNonInstructions()
    {
        Parse("\"Block\"\n\tA = \"1\"\n\t\"Note\"\n\tif A == \"1\"\n\t\tA += \"2\"\n\t\tA += \"3\"\n\tA += \"4\"");
        var children = root.To.OutEdgesRaw;
        Assert.Equal(2, children.Count);
        Assert.Equal("Note", children[1].To.Value);
        var condition = Successor(children[0].To);
        var after = Successor(condition);
        Assert.Empty(GraphUtil.GetQueryOut(after, "Next", null));
        var inner = Assert.Single(condition.OutEdgesRaw, e => ReferenceEquals(e.Meta, Empty)).To;
        Assert.NotSame(after, Successor(inner));
        Assert.Empty(GraphUtil.GetQueryOut(Successor(inner), "Next", null));
    }

    [Fact]
    public void BodyEditPreservesTheOnlyReferenceToAContinuation()
    {
        var successor = root.To.AddVertex(next, "Following");
        var errors = parser.Process(root, "\"Child\"", CodeRepresentationEnum.ManyLinesExcludingParent, out _);
        Assert.NotNull(errors);
        Assert.Empty(errors);
        Assert.Same(successor, Successor(root.To));
        Assert.Equal(DisposeStateEnum.Live, successor.DisposedState);
    }

    [Fact]
    public void LongSequenceHasOneHeadAndNoDuplicateEdges()
    {
        const int count = 1024;
        Parse("\"Block\"\r\n" + string.Join("\r\n", Enumerable.Repeat("\tA += \"1\"", count)));
        var node = Assert.Single(root.To.OutEdgesRaw).To;
        var seen = new HashSet<IVertex>(ReferenceEqualityComparer.Instance) { node };
        for (int i = 1; i < count; i++)
        {
            node = Successor(node);
            Assert.True(seen.Add(node));
        }
        Assert.Empty(GraphUtil.GetQueryOut(node, "Next", null));
    }

    [Fact]
    public void RawInstructionUsesTheExplicitTypeBeforeAttachingToItsBlock()
    {
        Parse("\"Block\"\n\tA = \"1\"");
        var assignment = GraphUtil.GetQueryOutFirst(Assert.Single(root.To.OutEdgesRaw).To, "$Is", null);
        var uml = MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroUML");
        string prefix = uml.OutEdges.Any(e => ReferenceEquals(e.To, assignment)) ? "" :
            uml.OutEdges.First(e => e.To.OutEdges.Any(t => ReferenceEquals(t.To, assignment))).To.Value + "\\";
        string path = $@"@$GraphRoot:\System\Meta\ZeroUML\{prefix}{assignment.Value}";
        Parse($"\"Block\"\n\tA = \"1\"\n\t<\"raw\">\n\t\t\"Note\"\n\t\t<@$Is :: {path}>\n\tA += \"2\"");
        var raw = Successor(Assert.Single(root.To.OutEdgesRaw).To);
        Assert.Equal("raw", raw.Value);
        Assert.Same(assignment, GraphUtil.GetQueryOutFirst(raw, "$Is", null));
        Assert.NotNull(Successor(raw));
    }

    [Fact]
    public void ALocalFieldNamedNextIsNotTheInstructionContinuation()
    {
        Parse("\"Block\"\n\t\"Next\"\n\t<@Next :: \"ordinary\">\n\tA = \"1\"\n\tA += \"1\"");
        var children = root.To.OutEdgesRaw;
        Assert.Equal(3, children.Count);
        Assert.Same(children[0].To, children[1].Meta);
        Assert.NotSame(next, children[1].Meta);
        Assert.NotNull(Successor(children[2].To));
    }

    [Theory]
    [InlineData("\"missing quote")]
    [InlineData("'missing identifier end")]
    [InlineData("\"missing\n\t\"unrelated\"")]
    [InlineData("<@Class :: \"unfinished>")]
    [InlineData("<@Class :: >")]
    [InlineData("< :: \"anonymous\">")]
    public void TruncatedInputPreservesTheOldGraphAndReportsAnError(string text)
    {
        Parse("\"Block\"\n\t\"Keep\"");
        IVertex keep = Assert.Single(root.To.OutEdgesRaw).To;
        var errors = parser.Process(root, text, CodeRepresentationEnum.VertexAndManyLines, out _);
        Assert.NotNull(errors);
        Assert.NotEmpty(errors.OutEdgesRaw);
        Assert.Same(errors, GraphUtil.GetQueryOutFirst(root.To, "$ParseArtefacts", null));
        Assert.Same(keep, GraphUtil.GetQueryOutFirst(root.To, null, "Keep"));
        Parse("\"Recovered\"");
        Assert.Empty(root.To.OutEdgesRaw);
    }

    [Fact]
    public void QuotedSeparatorsAndEscapesAreLiteralData()
    {
        Parse("\"Block\"\n\t<\"a::b\">\n\t\"quoted %\"value%\"%%\"");
        Assert.Equal("a::b", root.To.OutEdgesRaw[0].To.Value);
        Assert.Equal("quoted \"value\"%", root.To.OutEdgesRaw[1].To.Value);
    }

    [Theory]
    [InlineData("A = \"1\"")]
    [InlineData("if A == \"0\"")]
    public void ExplicitNextMetaIsPreserved(string statement)
    {
        Parse($"\"Block\"\r\n\t{statement}\r\n\t\t<@Next :: \"Manual\">");
        IVertex first = Assert.Single(root.To.OutEdgesRaw).To;
        Assert.Equal("Manual", Successor(first).Value);
    }
}
