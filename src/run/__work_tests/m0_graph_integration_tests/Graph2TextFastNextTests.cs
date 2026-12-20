using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Graph2TextFastNextTests : IDisposable
{
    private static IVertex Language => MinusZero.Instance.DefaultFormalTextLanguage;
    private static IVertex Empty => MinusZero.Instance.Empty;
    private readonly Graph2TextProcessingFast generator;
    private readonly IEdge root;
    private readonly IVertex next;

    public Graph2TextFastNextTests(BootstrapFixture fixture)
    {
        generator = new Graph2TextProcessingFast(Language);
        root = MinusZero.Instance.TempStore.Root.AddVertexAndReturnEdge(Empty, "Block");
        next = GraphUtil.GetQueryOutFirst(Language, "NextAtomEdge", null);
        Assert.NotNull(next);
    }

    public void Dispose() => root.From.DeleteEdge(root);

    private string Write() => generator.Process(root, CodeRepresentationEnum.VertexAndManyLines);

    [Fact]
    public void DirectInstructionsPrecedeContinuationsAndNestedBlocksKeepTheirIndent()
    {
        var a = root.To.AddVertex(Empty, "A");
        var b = root.To.AddVertex(Empty, "B");
        var c = a.AddVertex(next, "C");
        c.AddVertex(Empty, "inner1").AddVertex(next, "inner2");
        c.AddVertex(next, "D");
        a.AddVertex(next, "E");
        b.AddVertex(next, "F");
        var originalEdges = a.OutEdgesRaw.ToArray();
        var originalIncoming = c.InEdgesRaw.ToArray();

        const string expected = "\"Block\"\r\n\t\"A\"\r\n\t\"B\"\r\n\t\"C\"\r\n\t\t\"inner1\"\r\n\t\t\"inner2\"\r\n\t\"D\"\r\n\t\"E\"\r\n\t\"F\"";
        Assert.Equal(expected, Write());
        Assert.Equal(originalEdges, a.OutEdgesRaw);
        Assert.Equal(originalIncoming, c.InEdgesRaw);
        Assert.Same(next, originalEdges[0].Meta);
        Assert.Equal(expected, new Graph2TextProcessing(Language).Process(root, CodeRepresentationEnum.VertexAndManyLines));
    }

    [Fact]
    public void CycleTerminatesAndDoesNotHideTheNextBranch()
    {
        var a = root.To.AddVertex(Empty, "A");
        var b = a.AddVertex(next, "B");
        var back = b.AddEdge(next, a);
        a.AddVertex(next, "C");
        try
        {
            Assert.Equal("\"Block\"\r\n\t\"A\"\r\n\t\"B\"\r\n\t\"C\"", Write());
        }
        finally
        {
            b.DeleteEdge(back);
        }
    }

    [Fact]
    public void LinearFragmentIncludesSuccessorsButSingleEdgeStaysWithinTheSelectedInstruction()
    {
        var edge = root.To.AddVertexAndReturnEdge(Empty, "A");
        edge.To.AddVertex(next, "B").AddVertex(next, "C");
        var original = new Graph2TextProcessing(Language);
        foreach (var mode in Enum.GetValues<CodeRepresentationEnum>())
        {
            string actual = generator.Process(edge, mode);
            Assert.NotNull(actual);
            Assert.Equal(original.Process(edge, mode), actual);
            if (mode == CodeRepresentationEnum.LinearizedManyLines)
                Assert.Equal("\"A\"\r\n\"B\"\r\n\"C\"", actual);
            else
                Assert.DoesNotContain("\"B\"", actual);
        }
    }

    [Fact]
    public void IterativeNextTraversalHandlesTenThousandStepsWithoutChangingInput()
    {
        const int length = 10_000;
        var current = root.To.AddVertex(Empty, "Step0");
        var chain = new List<IEdge>(length);
        for (int i = 1; i <= length; i++)
        {
            var edge = current.AddVertexAndReturnEdge(next, "Step" + i);
            chain.Add(edge);
            current = edge.To;
        }
        try
        {
            string[] lines = Write().Split("\r\n");
            Assert.Equal(length + 2, lines.Length);
            for (int i = 0; i <= length; i++)
                Assert.Equal($"\t\"Step{i}\"", lines[i + 1]);
            foreach (var edge in chain)
                Assert.Same(edge, Assert.Single(edge.From.OutEdgesRaw));
        }
        finally
        {
            // Graph disposal itself may recurse through owned vertices.
            for (int i = chain.Count - 1; i >= 0; i--)
                chain[i].From.DeleteEdge(chain[i]);
        }
    }

    [Fact]
    public void LinkToALocalVertexResolvesToTheSameObjectAfterParsing()
    {
        IVertex target = root.To.AddVertex(Empty, "LocalTarget");
        IVertex link = MinusZero.Instance.Root.Get(false, @"System\Meta\Base\Link");
        root.To.AddVertex(Empty, "Origin").AddEdge(link, target);
        string text = Write();
        Assert.DoesNotContain("LINK NOT FOUND", text);
        Assert.Contains("@LocalTarget", text);
        IEdge copy = root.From.AddVertexAndReturnEdge(Empty, "Copy");
        try
        {
            var errors = MinusZero.Instance.DefaultFormalTextParser.Parse(
                copy, text, CodeRepresentationEnum.VertexAndManyLines, out _);
            Assert.Empty(errors);
            IVertex local = GraphUtil.GetQueryOutFirst(copy.To, null, "LocalTarget");
            Assert.NotNull(local);
            IVertex origin = GraphUtil.GetQueryOutFirst(copy.To, null, "Origin");
            Assert.Same(local, GraphUtil.GetQueryOutFirst(origin, "Link", null));
        }
        finally
        {
            copy.From.DeleteEdge(copy);
        }
    }

    [Fact]
    public void AddressOfAContinuationAccountsForItsDirectSibling()
    {
        var first = root.To.AddVertex(Empty, "Repeated");
        var second = first.AddVertex(next, "Repeated");
        var link = MinusZero.Instance.Root.Get(false, @"System\Meta\Base\Link");
        root.To.AddEdge(link, second);
        Assert.Contains("@Repeated<<\"2\">>", Write());
    }

    [Fact]
    public void EmptySentinelAndSameNamedLiteralAreDistinct()
    {
        var meta = root.To.AddVertex(Empty, "Field");
        root.To.AddEdge(meta, Empty);
        root.To.AddVertex(meta, "$Empty");
        string text = Write();
        Assert.Contains("<@Field :: @$Empty>", text);
        Assert.Contains("<@Field :: \"$Empty\">", text);
    }

    [Fact]
    public void NextWithTheSameNameButAnotherIdentityIsData()
    {
        var impostor = root.To.AddVertex(Empty, next.Value);
        root.To.AddVertex(Empty, "Item").AddVertex(impostor, "Nested");
        Assert.Contains($"\r\n\t\t<@{next.Value} :: \"Nested\">", Write());
    }

    [Fact]
    public void ForcedMetaAndDuplicateNamesUseAnUnambiguousSegment()
    {
        var meta = root.To.AddVertex(Empty, "Forced");
        meta.AddVertex(root.To.AddVertex(Empty, "$ForceMetaInLink"), "");
        var link = MinusZero.Instance.Root.Get(false, @"System\Meta\Base\Link");
        var target = root.To.AddVertex(meta, "Target");
        root.To.AddEdge(link, target);
        Assert.Contains("@Forced:>", Write());
        root.To.AddVertex(meta, "Another");
        Assert.Contains("@Forced:Target>", Write());
        root.To.AddVertex(meta, "Target");
        Assert.Contains("@Forced:Target<<\"1\">>", Write());
    }

    [Fact]
    public void ReusedGeneratorTracksGraphEditsAndPreservesEscaping()
    {
        var random = new Random(2051);
        var original = new Graph2TextProcessing(Language);
        var branch = root.To.AddVertex(Empty, "branch");
        string[] values = ["", "a", "a", "A\\B", "c\td", "q\"uote", "é\r\ną", "if", "(*"];
        for (int round = 0; round < 12; round++)
        {
            var child = branch.AddVertex(Empty, values[random.Next(values.Length)]);
            child.AddVertex(next, values[random.Next(values.Length)]);
            string expected = original.Process(root, CodeRepresentationEnum.VertexAndManyLines);
            Assert.False(string.IsNullOrEmpty(expected));
            Assert.Equal(expected, Write());
            Assert.Equal(expected, Write());
        }
    }
}
