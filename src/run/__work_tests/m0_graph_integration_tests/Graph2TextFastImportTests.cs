using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Graph2TextFastImportTests : IDisposable
{
    private readonly Graph2TextProcessingFast processor;
    private readonly IEdge container;
    private readonly IVertex package;
    private readonly IVertex function;
    private readonly IVertex baseMetas;
    private readonly IVertex link;
    private static IVertex Empty => MinusZero.Instance.Empty;

    public Graph2TextFastImportTests(BootstrapFixture fixture)
    {
        _ = fixture;
        processor = new Graph2TextProcessingFast(MinusZero.Instance.DefaultFormalTextLanguage);
        IVertex root = MinusZero.Instance.Root;
        baseMetas = root.Get(false, @"System\Meta\Base");
        link = GraphUtil.GetQueryOutFirst(baseMetas, null, "Link");
        container = root.Get(false, @"System\Lib").AddVertexAndReturnEdge(Empty, $"FastImports{Guid.NewGuid():N}");
        package = container.To.AddVertex(Empty, "Package");
        function = package.AddVertex(Empty, "Function");
    }

    public void Dispose() => container.From.DeleteEdge(container);

    [Fact]
    public void AllFourLocalImportKeywordsPreserveTheirAliasesAndModifiers()
    {
        string[] declarations =
        {
            "import \"named\" @System\\Lib\\Std",
            "import \"namedMeta\" @System\\Lib\\Std meta",
            "import @System\\Lib\\Std direct",
            "import @System\\Lib\\Std direct meta"
        };
        IEdge source = function.AddVertexAndReturnEdge(Empty, "Source");
        Parse(source, "\"ImportHost\"\r\n\t" + string.Join("\r\n\t", declarations));

        string[] lines = Generate(source).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(declarations, lines.Where(line => line.StartsWith("import ", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("$Import", @"scopeModel\:ScopeItem")]
    [InlineData("$ImportMeta", @"scopeModel\ScopeItem")]
    [InlineData("$ImportDirect", ":ScopeItem")]
    [InlineData("$ImportDirectMeta", "ScopeItem")]
    public void InheritedImportRoundTripsInEveryRepresentation(string kind, string shortcut)
    {
        IVertex library = AddLibrary("Library", out IVertex item);
        Declare(package, kind, library);

        foreach (CodeRepresentationEnum representation in Enum.GetValues<CodeRepresentationEnum>())
        {
            bool oneLine = representation == CodeRepresentationEnum.EdgeOneLine;
            IEdge source = function.AddVertexAndReturnEdge(oneLine ? item : Empty, "If");
            if (oneLine)
                source.To.AddVertex(Empty, "HiddenChild");
            else
                source.To.AddEdge(link, item);

            string text = Generate(source, representation);
            Assert.Contains("@" + shortcut, text);
            Assert.DoesNotContain("import ", text);
            if (oneLine)
                Assert.DoesNotContain("HiddenChild", text);
            if (representation == CodeRepresentationEnum.ManyLinesExcludingParent)
                Assert.DoesNotContain("\"If\"", text);

            IEdge destination = function.AddVertexAndReturnEdge(Empty, "Destination");
            IEdge parsed = Parse(destination, text, representation);
            if (oneLine)
                Assert.Same(item, parsed.Meta);
            else
                Assert.Same(item, LinkTarget(parsed));
        }
    }

    [Theory]
    [InlineData("$ImportMeta", @"scopeModel\ScopeItem")]
    [InlineData("$ImportDirectMeta", "ScopeItem")]
    public void ConflictingParentsPreventUsingEitherShortcutOrTheFartherImport(string kind, string shortcut)
    {
        IVertex first = AddLibrary("First", out IVertex item);
        IVertex second = AddLibrary("Second", out _);
        IVertex otherParent = package.AddVertex(Empty, "OtherFunction");
        IEdge instruction = Reference(function, item);
        otherParent.AddEdge(link, instruction.To);
        Declare(function, kind, first);
        Declare(otherParent, kind, second);
        Declare(package, kind, first);

        string text = Generate(instruction);
        Assert.DoesNotContain("@" + shortcut + ">", text);
        Assert.Same(item, LinkTarget(Parse(instruction, text)));
    }

    [Fact]
    public void RepeatedNearerImportWinsThroughIncomingLinksAndACycle()
    {
        IVertex nearer = AddLibrary("Nearer", out IVertex item);
        IVertex otherParent = package.AddVertex(Empty, "OtherFunction");
        IEdge instruction = Reference(function, item);
        otherParent.AddEdge(link, instruction.To);
        Declare(package, "$ImportMeta", AddLibrary("Farther", out _));
        Declare(function, "$ImportMeta", nearer);
        Declare(otherParent, "$ImportMeta", nearer);
        IEdge forward = function.AddEdge(link, otherParent);
        IEdge back = otherParent.AddEdge(link, function);
        try
        {
            string text = Generate(instruction);
            Assert.Contains(@"@scopeModel\ScopeItem", text);
            Assert.Same(item, LinkTarget(Parse(instruction, text)));
        }
        finally
        {
            otherParent.DeleteEdge(back);
            function.DeleteEdge(forward);
        }
    }

    [Fact]
    public void ReuseRechecksNestedImportsAndDoesNotLeakScopeAcrossFragments()
    {
        IVertex inherited = AddLibrary("Inherited", out IVertex item);
        Declare(package, "$ImportDirectMeta", inherited);
        IEdge instruction = Reference(function, item);
        string original = Generate(instruction);
        Assert.Contains("@ScopeItem>", original);

        IEdge nested = instruction.To.AddVertexAndReturnEdge(Empty, "Nested");
        Declare(nested.To, "$ImportDirectMeta", AddLibrary("Local", out _));
        string shadowed = Generate(instruction);
        Assert.Contains("import ", shadowed);
        Assert.DoesNotContain("@ScopeItem>", shadowed);
        IEdge destination = function.AddVertexAndReturnEdge(Empty, "Destination");
        Assert.Same(item, LinkTarget(Parse(destination, shadowed)));

        instruction.To.DeleteEdge(nested);
        Assert.Equal(original, Generate(instruction));
        IEdge outside = Reference(container.To, item);
        string unscoped = Generate(outside);
        Assert.DoesNotContain("@ScopeItem>", unscoped);
        Assert.Same(item, LinkTarget(Parse(outside, unscoped)));
    }

    [Fact]
    public void LocalVertexPreventsAnImportedShortcutFromRebindingTheLink()
    {
        IVertex library = AddLibrary("Library", out IVertex item);
        Declare(package, "$ImportDirectMeta", library);
        IEdge instruction = function.AddVertexAndReturnEdge(Empty, "If");
        instruction.To.AddVertex(Empty, "ScopeItem");
        instruction.To.AddEdge(link, item);

        string text = Generate(instruction);
        Assert.DoesNotContain("@ScopeItem>", text);
        Assert.Same(item, LinkTarget(Parse(instruction, text)));
    }

    [Fact]
    public void NamedImportEscapesTheAliasAndPreservesNestedSegments()
    {
        IVertex library = container.To.AddVertex(Empty, "Library");
        IVertex symbol = library.AddVertex(Empty, "Namespace").AddVertex(Empty, "Symbol");
        Declare(package, "$ImportMeta", library, "scope model");
        IEdge instruction = Reference(function, symbol);

        string text = Generate(instruction);
        Assert.Contains(@"@'scope model'\Namespace\Symbol", text);
        Assert.Same(symbol, LinkTarget(Parse(instruction, text)));
    }

    [Theory]
    [InlineData("$ImportMeta")]
    [InlineData("$ImportDirectMeta")]
    public void ImportShadowingTheRootPathCannotRedirectAReference(string kind)
    {
        AddLibrary("Library", out IVertex item);
        IVertex shadow = container.To.AddVertex(Empty, "Shadow");
        IVertex shadowSystem = shadow.AddVertex(Empty, "System");
        shadowSystem.AddVertex(Empty, "Lib").AddVertex(Empty, container.To.Value)
            .AddVertex(Empty, "Library").AddVertex(Empty, "ScopeItem");
        Declare(package, kind, kind == "$ImportMeta" ? shadowSystem : shadow, "System");
        IEdge instruction = Reference(function, item);

        Assert.Same(item, LinkTarget(Parse(instruction, Generate(instruction))));
    }

    private IVertex AddLibrary(string name, out IVertex item)
    {
        IVertex library = container.To.AddVertex(Empty, name);
        item = library.AddVertex(Empty, "ScopeItem");
        return library;
    }

    private IEdge Reference(IVertex parent, IVertex item)
    {
        IEdge instruction = parent.AddVertexAndReturnEdge(Empty, "If");
        instruction.To.AddEdge(link, item);
        return instruction;
    }

    private void Declare(IVertex owner, string kind, IVertex target, string alias = "scopeModel")
    {
        IVertex meta = GraphUtil.GetQueryOutFirst(baseMetas, null, kind);
        Assert.NotNull(meta);
        if (kind is "$Import" or "$ImportMeta")
            meta = owner.AddVertex(meta, alias);
        owner.AddEdge(meta, target);
    }

    private string Generate(IEdge source, CodeRepresentationEnum representation = CodeRepresentationEnum.VertexAndManyLines)
    {
        string text = processor.Process(source, representation);
        Assert.False(string.IsNullOrWhiteSpace(text), $"No text for {representation}.");
        return text;
    }

    private static IEdge Parse(IEdge destination, string text,
        CodeRepresentationEnum representation = CodeRepresentationEnum.VertexAndManyLines)
    {
        IVertex errors = MinusZero.Instance.DefaultFormalTextParser.Parse(destination, text, representation, out IEdge parsed);
        Assert.NotNull(errors);
        Assert.True(!errors.Any(), $"{representation}: {string.Join(", ", errors.Select(e => e.To.Value))}\n{text}");
        return parsed ?? destination;
    }

    private static IVertex LinkTarget(IEdge parsed) =>
        Assert.Single(GraphUtil.GetSubGraphWithoutLinksAsList(parsed.To)
            .SelectMany(vertex => GraphUtil.GetQueryOut(vertex, "Link", null))).To;
}
