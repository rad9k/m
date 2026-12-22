using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode.Helpers;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class InheritedImportScopeTests
{
    public InheritedImportScopeTests(BootstrapFixture fixture)
    {
        _ = fixture;
    }

    [Theory]
    [InlineData("$Import", @"scopeModel\:ScopeItem")]
    [InlineData("$ImportMeta", @"scopeModel\ScopeItem")]
    [InlineData("$ImportDirect", ":ScopeItem")]
    [InlineData("$ImportDirectMeta", "ScopeItem")]
    public void PackageImportRoundTripsFromInstructionInEveryRepresentation(string kind, string shortcut)
    {
        foreach (CodeRepresentationEnum representation in new[]
        {
            CodeRepresentationEnum.VertexAndManyLines,
            CodeRepresentationEnum.EdgeAndManyLines,
            CodeRepresentationEnum.EdgeOneLine,
            CodeRepresentationEnum.LinearizedManyLines,
            CodeRepresentationEnum.ManyLinesExcludingParent
        })
        {
            using var graph = new ScopeGraph();
            IVertex library = graph.AddLibrary("Library");
            IVertex item = GraphUtil.GetQueryOutFirst(library, null, "ScopeItem");
            graph.Declare(graph.Package, kind, library);
            bool oneLine = representation == CodeRepresentationEnum.EdgeOneLine;
            IEdge source = graph.Instruction(oneLine ? item : graph.Empty);
            if (!oneLine)
                source.To.AddEdge(graph.Link, item);

            string text = Generate(source, representation);
            Assert.Contains("@" + shortcut, text);
            Assert.DoesNotContain("import ", text);

            IEdge destination = graph.Instruction(graph.Empty, "Destination");
            IEdge? parsedEdge = Parse(destination, text, representation);
            if (oneLine)
                Assert.Same(item, parsedEdge?.Meta);
            else
                Assert.Same(item, FindReference((parsedEdge ?? destination).To, graph.Link));
        }
    }

    [Theory]
    [InlineData("$ImportMeta", @"scopeModel\ScopeItem")]
    [InlineData("$ImportDirectMeta", "ScopeItem")]
    public void EqualDistanceConflictDoesNotChooseABranchOrAFartherImport(string kind, string shortcut)
    {
        using var graph = new ScopeGraph();
        IVertex first = graph.AddLibrary("FirstLibrary");
        IVertex second = graph.AddLibrary("SecondLibrary");
        IVertex item = GraphUtil.GetQueryOutFirst(first, null, "ScopeItem");
        IVertex otherParent = graph.Package.AddVertex(graph.Empty, "SecondFunction");
        IEdge instruction = graph.Instruction(graph.Empty);
        otherParent.AddEdge(graph.ScopeMeta, instruction.To);
        graph.Declare(graph.Function, kind, first);
        graph.Declare(otherParent, kind, second);
        graph.Declare(graph.Package, kind, first);

        Parse(instruction, $"\"If\"\r\n\t<@System\\Meta\\Base\\Link :: @{shortcut}>");
        Assert.Same(graph.Empty, instruction.To.OutEdgesRaw.Single().To);

        instruction.To.DeleteEdge(instruction.To.OutEdgesRaw.Single());
        instruction.To.AddEdge(graph.Link, item);
        string text = Generate(instruction, CodeRepresentationEnum.VertexAndManyLines);
        Assert.DoesNotContain("@" + shortcut + ">", text);

        Parse(instruction, text);
        Assert.Same(item, instruction.To.OutEdgesRaw.Single().To);
    }

    [Fact]
    public void ShortestDistanceAndRepeatedTargetsWorkAcrossAllowedIncomingEdgesAndACycle()
    {
        using var graph = new ScopeGraph();
        IVertex farther = graph.AddLibrary("Farther");
        IVertex nearer = graph.AddLibrary("Nearer");
        IVertex item = GraphUtil.GetQueryOutFirst(nearer, null, "ScopeItem");
        graph.Declare(graph.Package, "$ImportMeta", farther);

        IVertex otherParent = graph.Package.AddVertex(graph.Empty, "SecondFunction");
        IEdge instruction = graph.Instruction(graph.Empty);
        otherParent.AddEdge(graph.ScopeMeta, instruction.To);
        IEdge cycle = graph.Function.AddEdge(graph.ScopeMeta, otherParent);
        IEdge returnCycle = otherParent.AddEdge(graph.ScopeMeta, graph.Function);
        try
        {
            graph.Declare(graph.Function, "$ImportMeta", nearer);
            graph.Declare(otherParent, "$ImportMeta", nearer);
            Parse(instruction, "\"If\"\r\n\t<@System\\Meta\\Base\\Link :: @scopeModel\\ScopeItem>");
            Assert.Same(item, instruction.To.OutEdgesRaw.Single().To);

            List<IEdge> path = GraphUtil.GetEdgesBetweenVertexes_byInEdges(instruction.To, graph.Package);
            Assert.Equal(2, path.Count);
            Assert.Same(graph.Package, path[0].From);
            Assert.Same(instruction, path[1]);
            Assert.Null(GraphUtil.GetEdgesBetweenVertexes_byInEdges(instruction.To, nearer));
        }
        finally
        {
            otherParent.DeleteEdge(returnCycle);
            graph.Function.DeleteEdge(cycle);
        }
    }

    [Fact]
    public void TextImportShadowsPackageAndRemovingItRestoresPackageWithoutLeakingToAnotherFragment()
    {
        using var graph = new ScopeGraph();
        IVertex inherited = graph.AddLibrary("Inherited");
        IVertex local = graph.AddLibrary("Local");
        IVertex inheritedItem = GraphUtil.GetQueryOutFirst(inherited, null, "ScopeItem");
        IVertex localItem = GraphUtil.GetQueryOutFirst(local, null, "ScopeItem");
        graph.Declare(graph.Package, "$ImportDirectMeta", inherited);
        IEdge instruction = graph.Instruction(graph.Empty);
        const string body = "\"If\"\r\n\t<@System\\Meta\\Base\\Link :: @ScopeItem>";

        Parse(instruction, body + $"\r\n\timport @{graph.LibraryPath("Local")} direct meta");
        Assert.Same(localItem, instruction.To.OutEdgesRaw.First().To);
        string withLocalImport = Generate(instruction, CodeRepresentationEnum.VertexAndManyLines);
        Assert.Contains("import ", withLocalImport);
        Parse(instruction, withLocalImport);
        Assert.Contains(instruction.To.OutEdgesRaw, edge => ReferenceEquals(edge.To, localItem));

        Parse(instruction, body);
        Assert.Same(inheritedItem, instruction.To.OutEdgesRaw.Single().To);
        Assert.DoesNotContain("import ", Generate(instruction, CodeRepresentationEnum.VertexAndManyLines));

        IEdge outside = graph.Container.AddVertexAndReturnEdge(graph.Empty, "Outside");
        outside.To.AddEdge(graph.Link, inheritedItem);
        Assert.DoesNotContain("@ScopeItem>", Generate(outside, CodeRepresentationEnum.VertexAndManyLines));
        Parse(outside, body);
        Assert.Same(graph.Empty, outside.To.OutEdgesRaw.Single().To);
    }

    [Fact]
    public void DeeperImportIsPreservedButDoesNotShadowTheFragment()
    {
        using var graph = new ScopeGraph();
        IVertex inherited = graph.AddLibrary("Inherited");
        IVertex item = GraphUtil.GetQueryOutFirst(inherited, null, "ScopeItem");
        IVertex local = graph.AddLibrary("Local");
        graph.Declare(graph.Package, "$ImportDirectMeta", inherited);
        IEdge instruction = graph.Instruction(graph.Empty);
        IVertex nested = instruction.To.AddVertex(graph.Empty, "Nested");
        graph.Declare(nested, "$ImportDirectMeta", local);
        instruction.To.AddEdge(graph.Link, item);

        string text = Generate(instruction, CodeRepresentationEnum.VertexAndManyLines);
        Assert.Contains("import ", text);
        Assert.Contains("@ScopeItem>", text);

        Parse(instruction, text);
        Assert.Same(item, FindReference(instruction.To, graph.Link));
        IVertex parsedNested = GraphUtil.GetQueryOutFirst(instruction.To, null, "Nested");
        Assert.Same(local, GraphUtil.GetQueryOutFirst(parsedNested, "$ImportDirectMeta", null));
    }

    [Fact]
    public void GeneratorDoesNotUseAnImportedShortNameThatTheParserWouldResolveLocally()
    {
        using var graph = new ScopeGraph();
        IVertex library = graph.AddLibrary("Library");
        IVertex item = GraphUtil.GetQueryOutFirst(library, null, "ScopeItem");
        graph.Declare(graph.Package, "$ImportDirectMeta", library);
        IEdge instruction = graph.Instruction(graph.Empty);
        instruction.To.AddVertex(graph.Empty, "ScopeItem");
        instruction.To.AddEdge(graph.Link, item);

        string text = Generate(instruction, CodeRepresentationEnum.VertexAndManyLines);
        Assert.DoesNotContain("@ScopeItem>", text);

        Parse(instruction, text);
        Assert.Same(item, FindReference(instruction.To, graph.Link));
    }

    [Fact]
    public void NamedImportSupportsAnEscapedAliasAndMultiplePathSegments()
    {
        using var graph = new ScopeGraph();
        IVertex library = graph.AddLibrary("Library");
        IVertex item = library.AddVertex(graph.Empty, "Namespace").AddVertex(graph.Empty, "Symbol");
        const string reference = "\t<@System\\Meta\\Base\\Link :: @'scope model'\\Namespace\\Symbol>";
        graph.Declare(graph.Package, "$ImportMeta", library, "scope model");
        IEdge instruction = graph.Instruction(graph.Empty);
        Parse(instruction, "\"If\"\r\n" + reference);
        Assert.Same(item, FindReference(instruction.To, graph.Link));

        string text = Generate(instruction, CodeRepresentationEnum.VertexAndManyLines);
        Assert.Contains(@"@'scope model'\Namespace\Symbol", text);
        Parse(instruction, text);
        Assert.Same(item, FindReference(instruction.To, graph.Link));
    }

    [Theory]
    [InlineData("$ImportMeta")]
    [InlineData("$ImportDirectMeta")]
    public void InheritedImportsCannotRebindALinkWithTheFullRootPath(string kind)
    {
        using var graph = new ScopeGraph();
        IVertex library = graph.AddLibrary("Library");
        IVertex item = GraphUtil.GetQueryOutFirst(library, null, "ScopeItem");
        IVertex shadow = graph.Container.AddVertex(graph.Empty, "ShadowRoot");
        IVertex shadowSystem = shadow.AddVertex(graph.Empty, "System");
        shadowSystem.AddVertex(graph.Empty, "Lib")
            .AddVertex(graph.Empty, graph.Container.Value)
            .AddVertex(graph.Empty, "Library")
            .AddVertex(graph.Empty, "ScopeItem");
        graph.Declare(graph.Package, kind, kind == "$ImportMeta" ? shadowSystem : shadow, "System");
        IEdge instruction = graph.Instruction(graph.Empty);
        instruction.To.AddEdge(graph.Link, item);

        string text = Generate(instruction, CodeRepresentationEnum.VertexAndManyLines);
        Parse(instruction, text);
        Assert.Same(item, FindReference(instruction.To, graph.Link));
    }

    [Fact]
    public void PackageImportIsVisibleWhenEditingAnIfInstruction()
    {
        using var graph = new ScopeGraph();
        IVertex library = graph.AddLibrary("Library");
        graph.Declare(graph.Package, "$ImportDirectMeta", library);
        IEdge functionBody = graph.Instruction(graph.Empty, "Code");
        IEdge? parsedBody = Parse(functionBody, "if \"1\" == \"1\"\r\n\tvariable \"scoped\" @ScopeItem",
            CodeRepresentationEnum.LinearizedManyLines);
        Assert.NotNull(parsedBody);

        IEdge instruction = graph.Function.AddEdge(parsedBody.Meta, parsedBody.To);
        graph.Function.AddEdge(graph.ScopeMeta, instruction.To);
        string text = Generate(instruction, CodeRepresentationEnum.EdgeAndManyLines);
        Assert.Contains("if ", text);
        Assert.Contains("variable \"scoped\" @ScopeItem", text);
        Assert.DoesNotContain("import ", text);
        IEdge? reparsed = Parse(instruction, text, CodeRepresentationEnum.EdgeAndManyLines);
        Assert.NotNull(reparsed);
        Assert.Contains("variable \"scoped\" @ScopeItem",
            Generate(reparsed, CodeRepresentationEnum.EdgeAndManyLines));
    }

    [Fact]
    public void EmptyMetaAncestorsExposePackageImportDuringParseAndGenerate()
    {
        using var graph = new ScopeGraph();
        IVertex library = graph.AddLibrary("Library");
        IVertex item = GraphUtil.GetQueryOutFirst(library, null, "ScopeItem");
        graph.Declare(graph.Package, "$ImportDirectMeta", library);
        IVertex function = graph.Package.AddVertex(graph.Empty, "EmptyFunction");
        IEdge instruction = function.AddVertexAndReturnEdge(graph.Empty, "If");

        Parse(instruction, "\"If\"\r\n\t<@System\\Meta\\Base\\Link :: @ScopeItem>");
        Assert.Same(item, FindReference(instruction.To, graph.Link));

        string text = Generate(instruction, CodeRepresentationEnum.VertexAndManyLines);
        Assert.Contains("@ScopeItem>", text);
        Assert.DoesNotContain("import ", text);
        Parse(instruction, text);
        Assert.Same(item, FindReference(instruction.To, graph.Link));
    }

    [Fact]
    public void NestedEmptyMetaVertexSeesAncestorImport()
    {
        using var graph = new ScopeGraph();
        IVertex library = graph.AddLibrary("Library");
        IVertex item = GraphUtil.GetQueryOutFirst(library, null, "ScopeItem");
        graph.Declare(graph.Package, "$ImportDirectMeta", library);
        IEdge instruction = graph.Instruction(graph.Empty);
        IEdge nested = instruction.To.AddVertexAndReturnEdge(graph.Empty, "Nested");

        IEdge parsedNested = Parse(nested, "\"Nested\"\r\n\t<@System\\Meta\\Base\\Link :: @ScopeItem>") ?? nested;
        Assert.Same(item, FindReference(parsedNested.To, graph.Link));

        parsedNested.To.DeleteEdge(parsedNested.To.OutEdgesRaw.Single());
        parsedNested.To.AddEdge(graph.Link, item);
        string text = Generate(parsedNested, CodeRepresentationEnum.VertexAndManyLines);
        Assert.Contains("@ScopeItem>", text);
        Assert.DoesNotContain("import ", text);
        IEdge reparsedNested = Parse(parsedNested, text) ?? parsedNested;
        Assert.Same(item, FindReference(reparsedNested.To, graph.Link));
    }

    [Fact]
    public void ForeignMetaStillDoesNotExposeImportsWhenEmptyMetaAncestorsAreFollowed()
    {
        using var graph = new ScopeGraph();
        IVertex library = graph.AddLibrary("Library");
        IVertex item = GraphUtil.GetQueryOutFirst(library, null, "ScopeItem");
        graph.Declare(graph.Package, "$ImportDirectMeta", library);
        IEdge instruction = graph.Instruction(graph.Empty);
        IVertex otherCodebase = graph.Container.AddVertex(graph.Empty, "UnrelatedComponent");
        graph.Declare(otherCodebase, "$ImportDirectMeta", graph.AddLibrary("UnrelatedLibrary"));
        IVertex foreignMeta = graph.Container.AddVertex(graph.Empty, "UsesOtherComponent");
        otherCodebase.AddEdge(foreignMeta, instruction.To);

        Parse(instruction, "\"If\"\r\n\t<@System\\Meta\\Base\\Link :: @ScopeItem>");
        Assert.Same(item, FindReference(instruction.To, graph.Link));
        string text = Generate(instruction, CodeRepresentationEnum.VertexAndManyLines);
        Assert.Contains("@ScopeItem>", text);
        Assert.DoesNotContain("Unrelated", text);
    }

    [Fact]
    public void ContainerEmptyMetaChildDoesNotSeeSiblingPackageImport()
    {
        using var graph = new ScopeGraph();
        IVertex library = graph.AddLibrary("Library");
        IVertex item = GraphUtil.GetQueryOutFirst(library, null, "ScopeItem");
        graph.Declare(graph.Package, "$ImportDirectMeta", library);
        IEdge outside = graph.Container.AddVertexAndReturnEdge(graph.Empty, "Outside");

        IEdge parsedOutside = Parse(outside, "\"If\"\r\n\t<@System\\Meta\\Base\\Link :: @ScopeItem>") ?? outside;
        Assert.Same(graph.Empty, parsedOutside.To.OutEdgesRaw.Single().To);

        parsedOutside.To.DeleteEdge(parsedOutside.To.OutEdgesRaw.Single());
        parsedOutside.To.AddEdge(graph.Link, item);
        string text = Generate(parsedOutside, CodeRepresentationEnum.VertexAndManyLines);
        Assert.DoesNotContain("@ScopeItem>", text);
        IEdge reparsedOutside = Parse(parsedOutside, text) ?? parsedOutside;
        Assert.Same(item, FindReference(reparsedOutside.To, graph.Link));
    }

    [Fact]
    public void LanguageCacheUsesExactMetasFromDeepPatternsAndDoesNotOpenWildcardPaths()
    {
        using var graph = new ScopeGraph();
        IVertex configured = MinusZero.Instance.DefaultFormalTextLanguage;
        IVertex language = graph.Container.AddVertex(graph.Empty, "TestLanguage");
        IVertex otherLanguage = graph.Container.AddVertex(graph.Empty, "OtherLanguage");
        foreach (IEdge option in configured.OutEdgesRaw.Where(e => e.Meta.Value?.ToString() != "Keywords"))
        {
            language.AddEdge(option.Meta, option.To);
            otherLanguage.AddEdge(option.Meta, option.To);
        }

        IEdge keywords = GraphUtil.GetQueryOutFirstEdge(configured, "Keywords", null);
        IEdge keyword = GraphUtil.GetQueryOut(keywords.To, "$Keyword", null).First();
        IVertex pattern = language.AddVertex(keywords.Meta, "Keywords").AddVertex(keyword.Meta, "Test pattern");
        otherLanguage.AddVertex(keywords.Meta, "Keywords").AddVertex(keyword.Meta, "Anonymous pattern")
            .AddVertex(graph.Empty, "Explicit empty meta");
        IVertex outer = graph.Container.AddVertex(graph.Empty, "PatternOuter");
        IVertex deep = graph.Container.AddVertex(graph.Empty, "PatternDeep");
        IVertex sameName = graph.Container.AddVertex(graph.Empty, "PatternDeep");
        IVertex any = graph.Container.AddVertex(graph.Empty, "(?<ANY>)");
        IVertex last = graph.Container.AddVertex(graph.Empty, "(?<LAST>)");
        IVertex ignored = graph.Container.AddVertex(graph.Empty, "OutsidePattern");
        IVertex external = graph.Container.AddVertex(graph.Empty, "External");
        external.AddVertex(ignored, "Do not follow");
        pattern.AddVertex(outer, "Nested").AddVertex(any, "Wildcard").AddVertex(deep, "Deep");
        pattern.AddVertex(last, "Last");
        pattern.AddEdge(graph.Link, external);

        var dictionary = new FormalTextLanguageDictinaries(language);
        IReadOnlySet<IVertex> allowed = dictionary.ImportAncestorMetas;
        Assert.Same(allowed, new FormalTextLanguageDictinaries(language).ImportAncestorMetas);
        Assert.Contains(deep, allowed);
        Assert.DoesNotContain(any, allowed);
        Assert.DoesNotContain(last, allowed);
        Assert.DoesNotContain(ignored, allowed);
        Assert.DoesNotContain(graph.Empty, allowed);
        IReadOnlySet<IVertex> otherAllowed = new FormalTextLanguageDictinaries(otherLanguage).ImportAncestorMetas;
        Assert.DoesNotContain(deep, otherAllowed);
        Assert.Contains(graph.Empty, otherAllowed);

        IVertex library = graph.AddLibrary("PatternLibrary");
        IVertex item = GraphUtil.GetQueryOutFirst(library, null, "ScopeItem");
        IVertex branch = graph.Container.AddVertex(graph.Empty, "Branch");
        IVertex blocked = graph.Container.AddVertex(graph.Empty, "Blocked");
        IVertex origin = graph.Container.AddVertex(graph.Empty, "Origin");
        graph.Declare(branch, "$ImportDirectMeta", library);
        graph.Declare(blocked, "$ImportDirectMeta", graph.AddLibrary("BlockedLibrary"));
        blocked.AddEdge(sameName, origin);
        branch.AddEdge(sameName, origin); // The rejected edge must not mark the source visited.
        branch.AddEdge(deep, origin);
        Assert.Equal(ImportScope.Resolution.Found,
            ImportScope.Capture(dictionary, origin, false, restrictToLanguageMetas: true).Resolve("ScopeItem", out IVertex resolved));
        Assert.Same(item, resolved);
    }

    private static string Generate(IEdge edge, CodeRepresentationEnum representation)
    {
        string text = MinusZero.Instance.DefaultFormalTextGenerator.Generate(edge, representation);
        Assert.False(string.IsNullOrWhiteSpace(text), $"No text for {representation}.");
        return text;
    }

    private static IEdge? Parse(IEdge edge, string text, CodeRepresentationEnum representation =
        CodeRepresentationEnum.VertexAndManyLines)
    {
        IVertex? errors = MinusZero.Instance.DefaultFormalTextParser.Parse(edge, text, representation, out IEdge parsed);
        Assert.NotNull(errors);
        Assert.True(!errors.Any(), $"{representation}: {string.Join(", ", errors.Select(e => e.To.Value))}\n{text}");
        return parsed;
    }

    private static IVertex? FindReference(IVertex root, IVertex link)
    {
        foreach (IVertex vertex in new[] { root }.Concat(GraphUtil.GetSubGraphWithoutLinksAsList(root)))
            foreach (IEdge edge in vertex.OutEdgesRaw)
                if (ReferenceEquals(edge.Meta, link) || edge.Meta.Value?.ToString() == "Link")
                    return edge.To;
        return null;
    }

    private sealed class ScopeGraph : IDisposable
    {
        private readonly IVertex libraryParent;
        private readonly IEdge fixture;
        private readonly IVertex baseMetas;

        internal ScopeGraph()
        {
            IVertex root = MinusZero.Instance.Root;
            libraryParent = root.Get(false, @"System\Lib");
            baseMetas = root.Get(false, @"System\Meta\Base");
            fixture = libraryParent.AddVertexAndReturnEdge(Empty, "ImportScope" + Guid.NewGuid().ToString("N"));
            Package = Container.AddVertex(Empty, "Package");
            ScopeMeta = GraphUtil.GetQueryOutFirst(MinusZero.Instance.DefaultFormalTextLanguage, "NextAtomEdge", null);
            Function = Package.AddVertex(ScopeMeta, "Function");
            Link = GraphUtil.GetQueryOutFirst(baseMetas, null, "Link");
        }

        internal IVertex Empty => MinusZero.Instance.Empty;
        internal IVertex Container => fixture.To;
        internal IVertex Package { get; }
        internal IVertex Function { get; }
        internal IVertex Link { get; }
        internal IVertex ScopeMeta { get; }

        internal IEdge Instruction(IVertex meta, string name = "If")
        {
            IEdge edge = Function.AddVertexAndReturnEdge(meta, name);
            Function.AddEdge(ScopeMeta, edge.To);
            return edge;
        }

        internal IVertex AddLibrary(string name)
        {
            IVertex library = Container.AddVertex(Empty, name);
            library.AddVertex(Empty, "ScopeItem");
            return library;
        }

        internal string LibraryPath(string name) => $@"System\Lib\{Container.Value}\{name}";

        internal void Declare(IVertex owner, string kind, IVertex target, string name = "scopeModel")
        {
            IVertex meta = GraphUtil.GetQueryOutFirst(baseMetas, null, kind);
            Assert.NotNull(meta);
            if (kind is "$Import" or "$ImportMeta")
            {
                IVertex alias = owner.AddVertex(meta, name);
                owner.AddEdge(alias, target);
            }
            else
                owner.AddEdge(meta, target);
        }

        public void Dispose() => libraryParent.DeleteEdge(fixture);
    }
}
