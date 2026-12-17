using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Graph2TextKeywordIdentityTests
{
    public Graph2TextKeywordIdentityTests(
        BootstrapFixture fixture)
    {
        _ = fixture;
    }

    [Fact]
    public void MatchGraphsRequiresExactConcreteMetaReference()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex expectedMeta =
                testRoot.AddVertex(null, "SharedMeta");
            IVertex collidingMeta =
                testRoot.AddVertex(null, "SharedMeta");
            IVertex keyword =
                testRoot.AddVertex(null, "keyword (?<value>)");
            keyword.AddVertex(expectedMeta, "(?<value>)");

            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge collidingEdge =
                graphParent.AddVertexAndReturnEdge(
                    collidingMeta,
                    "payload");
            IEdge exactEdge =
                graphParent.AddVertexAndReturnEdge(
                    expectedMeta,
                    "payload");
            Graph2TextProcessing processing =
                CreateProcessing();

            Assert.Empty(
                processing.MatchGraphs(
                    collidingEdge,
                    keyword,
                    out _));
            Assert.Contains(
                exactEdge,
                processing.MatchGraphs(
                    exactEdge,
                    keyword,
                    out _));
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void MatchGraphsRequiresExactNestedMetaReference()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex rootMeta =
                testRoot.AddVertex(null, "RootMeta");
            IVertex expectedNestedMeta =
                testRoot.AddVertex(null, "NestedMeta");
            IVertex collidingNestedMeta =
                testRoot.AddVertex(null, "NestedMeta");
            IVertex keyword =
                testRoot.AddVertex(null, "nested (?<value>)");
            IEdge keywordRootEdge =
                keyword.AddVertexAndReturnEdge(
                    rootMeta,
                    "(?<root>)");
            keywordRootEdge.To.AddVertex(
                expectedNestedMeta,
                "(?<value>)");

            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge graphRootEdge =
                graphParent.AddVertexAndReturnEdge(
                    rootMeta,
                    "root");
            graphRootEdge.To.AddVertex(
                collidingNestedMeta,
                "payload");
            Graph2TextProcessing processing =
                CreateProcessing();

            Assert.Null(
                processing.MatchGraphs(
                    graphRootEdge,
                    keyword,
                    out _));
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void MatchGraphsBacktracksToNestedCandidateThatCompletesPattern()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex rootMeta =
                testRoot.AddVertex(null, "RootMeta");
            IVertex nestedMeta =
                testRoot.AddVertex(null, "NestedMeta");
            IVertex requiredChildMeta =
                testRoot.AddVertex(null, "RequiredChild");
            IVertex keyword =
                testRoot.AddVertex(null, "backtracking");
            IEdge keywordRootEdge =
                keyword.AddVertexAndReturnEdge(
                    rootMeta,
                    "(?<root>)");
            IEdge nestedPatternEdge =
                keywordRootEdge.To.AddVertexAndReturnEdge(
                    nestedMeta,
                    "(?<nested>)");
            nestedPatternEdge.To.AddVertex(
                requiredChildMeta,
                "(?<child>)");
            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge graphRootEdge =
                graphParent.AddVertexAndReturnEdge(
                    rootMeta,
                    "root");
            IEdge incompleteNestedEdge =
                graphRootEdge.To.AddVertexAndReturnEdge(
                    nestedMeta,
                    "incomplete");
            IEdge completeNestedEdge =
                graphRootEdge.To.AddVertexAndReturnEdge(
                    nestedMeta,
                    "complete");
            IEdge requiredChildEdge =
                completeNestedEdge.To.AddVertexAndReturnEdge(
                    requiredChildMeta,
                    "child");
            Graph2TextProcessing processing =
                CreateProcessing();

            IList<IEdge> matchedEdges =
                processing.MatchGraphs(
                    graphRootEdge,
                    keyword,
                    out _);

            Assert.Contains(
                completeNestedEdge,
                matchedEdges);
            Assert.Contains(
                requiredChildEdge,
                matchedEdges);
            Assert.DoesNotContain(
                incompleteNestedEdge,
                matchedEdges);
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void MatchGraphsRequiresExactFixedLinkTargetReference()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex linkMeta = MinusZero.Instance.Root.Get(
                false,
                @"System\Meta\Base\Link");
            Assert.True(
                VertexOperations.IsLink_OldVersion(
                    linkMeta));

            IVertex expectedTarget =
                testRoot.AddVertex(null, "SharedTarget");
            IVertex collidingTarget =
                testRoot.AddVertex(null, "SharedTarget");
            IVertex keyword =
                testRoot.AddVertex(null, "fixed link");
            keyword.AddEdge(linkMeta, expectedTarget);

            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge collidingEdge =
                graphParent.AddEdge(
                    linkMeta,
                    collidingTarget);
            IEdge exactEdge =
                graphParent.AddEdge(
                    linkMeta,
                    expectedTarget);
            Graph2TextProcessing processing =
                CreateProcessing();

            Assert.Empty(
                processing.MatchGraphs(
                    collidingEdge,
                    keyword,
                    out _));
            Assert.Contains(
                exactEdge,
                processing.MatchGraphs(
                    exactEdge,
                    keyword,
                    out _));
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void MatchGraphsKeepsValueMatchingForNewLiteralTarget()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex meta =
                testRoot.AddVertex(null, "LiteralMeta");
            IVertex keyword =
                testRoot.AddVertex(null, "literal");
            IEdge keywordEdge =
                keyword.AddVertexAndReturnEdge(
                    meta,
                    "literal-value");
            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge graphEdge =
                graphParent.AddVertexAndReturnEdge(
                    meta,
                    "literal-value");
            Graph2TextProcessing processing =
                CreateProcessing();

            Assert.NotSame(
                keywordEdge.To,
                graphEdge.To);
            Assert.Contains(
                graphEdge,
                processing.MatchGraphs(
                    graphEdge,
                    keyword,
                    out _));
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void AnyMetaKeywordRequiresExactIsTargetReference()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex anyMeta =
                testRoot.AddVertex(null, "(?<ANY>)");
            IVertex expectedType =
                testRoot.AddVertex(null, "SharedType");
            IVertex collidingType =
                testRoot.AddVertex(null, "SharedType");
            IVertex keyword =
                testRoot.AddVertex(null, "typed (?<value>)");
            IEdge keywordRootEdge =
                keyword.AddVertexAndReturnEdge(
                    anyMeta,
                    "(?<value>)");
            keywordRootEdge.To.AddEdge(
                MinusZero.Instance.Is,
                expectedType);

            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IVertex graphMeta =
                testRoot.AddVertex(null, "DynamicMeta");
            IEdge collidingEdge =
                graphParent.AddVertexAndReturnEdge(
                    graphMeta,
                    "payload");
            collidingEdge.To.AddEdge(
                MinusZero.Instance.Is,
                collidingType);
            IEdge exactEdge =
                graphParent.AddVertexAndReturnEdge(
                    graphMeta,
                    "payload");
            exactEdge.To.AddEdge(
                MinusZero.Instance.Is,
                expectedType);
            Graph2TextProcessing processing =
                CreateProcessing();

            Assert.Null(
                processing.MatchGraphs(
                    collidingEdge,
                    keyword,
                    out _));
            Assert.Contains(
                exactEdge,
                processing.MatchGraphs(
                    exactEdge,
                    keyword,
                    out _));
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void AnyMetaRequiresExactTargetForLinkEdge()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex anyMeta =
                testRoot.AddVertex(null, "(?<ANY>)");
            IVertex linkMeta = MinusZero.Instance.Root.Get(
                false,
                @"System\Meta\Base\Link");
            IVertex expectedTarget =
                testRoot.AddVertex(null, "SharedTarget");
            IVertex collidingTarget =
                testRoot.AddVertex(null, "SharedTarget");
            IVertex keyword =
                testRoot.AddVertex(null, "fixed target");
            keyword.AddEdge(
                anyMeta,
                expectedTarget);
            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge collidingEdge =
                graphParent.AddEdge(
                    linkMeta,
                    collidingTarget);
            IEdge exactEdge =
                graphParent.AddEdge(
                    linkMeta,
                    expectedTarget);
            Graph2TextProcessing processing =
                CreateProcessing();

            Assert.Empty(
                processing.MatchGraphs(
                    collidingEdge,
                    keyword,
                    out _));
            Assert.Contains(
                exactEdge,
                processing.MatchGraphs(
                    exactEdge,
                    keyword,
                    out _));
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void AnyMetaKeepsValueMatchingForLiteralTarget()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex anyMeta =
                testRoot.AddVertex(null, "(?<ANY>)");
            IVertex graphMeta =
                testRoot.AddVertex(null, "GraphMeta");
            IVertex keyword =
                testRoot.AddVertex(null, "literal target");
            IEdge keywordEdge =
                keyword.AddVertexAndReturnEdge(
                    anyMeta,
                    "literal-value");
            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge graphEdge =
                graphParent.AddVertexAndReturnEdge(
                    graphMeta,
                    "literal-value");
            Graph2TextProcessing processing =
                CreateProcessing();

            Assert.NotSame(
                keywordEdge.To,
                graphEdge.To);
            Assert.Contains(
                graphEdge,
                processing.MatchGraphs(
                    graphEdge,
                    keyword,
                    out _));
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void GenerateSelectsKeywordByExactFirstMetaReference()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IVertex expectedMeta =
                testRoot.AddVertex(
                    null,
                    "CollisionMeta-" + Guid.NewGuid());
            IVertex collidingMeta =
                testRoot.AddVertex(
                    null,
                    expectedMeta.Value);
            IVertex collidingKeyword =
                testRoot.AddVertex(
                    null,
                    "colliding-meta-keyword (?<value>)");
            collidingKeyword.AddVertex(
                collidingMeta,
                "(?<value>)");
            IVertex exactKeyword =
                testRoot.AddVertex(
                    null,
                    "exact-meta-keyword (?<value>)");
            exactKeyword.AddVertex(
                expectedMeta,
                "(?<value>)");
            IVertex formalTextLanguage =
                CreateFormalTextLanguage(
                    testRoot,
                    collidingKeyword,
                    exactKeyword);
            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge graphRootEdge =
                graphParent.AddVertexAndReturnEdge(
                    MinusZero.Instance.Empty,
                    "Root");
            graphRootEdge.To.AddVertex(
                expectedMeta,
                "payload");
            Graph2TextProcessing processing =
                new Graph2TextProcessing(
                    formalTextLanguage);

            string generated =
                processing.Process(
                    graphRootEdge,
                    CodeRepresentationEnum
                        .VertexAndManyLines);

            Assert.Contains(
                "exact-meta-keyword",
                generated);
            Assert.DoesNotContain(
                "colliding-meta-keyword",
                generated);
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void GenerateUsesExactNestedMetaForPlaceholder()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            string uniqueSuffix =
                Guid.NewGuid().ToString("N");
            IVertex rootMeta =
                testRoot.AddVertex(
                    null,
                    "RootMeta-" + uniqueSuffix);
            IVertex expectedNestedMeta =
                testRoot.AddVertex(
                    null,
                    "NestedMeta-" + uniqueSuffix);
            IVertex collidingNestedMeta =
                testRoot.AddVertex(
                    null,
                    expectedNestedMeta.Value);
            IVertex keyword =
                testRoot.AddVertex(
                    null,
                    "nested-exact-marker-(?<value>)");
            IEdge keywordRootEdge =
                keyword.AddVertexAndReturnEdge(
                    rootMeta,
                    "(?<root>)");
            keywordRootEdge.To.AddVertex(
                expectedNestedMeta,
                "(?<value>)");
            IVertex formalTextLanguage =
                CreateFormalTextLanguage(
                    testRoot,
                    keyword);
            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge graphRootEdge =
                graphParent.AddVertexAndReturnEdge(
                    MinusZero.Instance.Empty,
                    "Root");
            IEdge graphKeywordRootEdge =
                graphRootEdge.To.AddVertexAndReturnEdge(
                    rootMeta,
                    "container");
            graphKeywordRootEdge.To.AddVertex(
                collidingNestedMeta,
                "wrong-" + uniqueSuffix);
            graphKeywordRootEdge.To.AddVertex(
                expectedNestedMeta,
                "right-" + uniqueSuffix);
            Graph2TextProcessing processing =
                new Graph2TextProcessing(
                    formalTextLanguage);

            string generated =
                processing.Process(
                    graphRootEdge,
                    CodeRepresentationEnum
                        .VertexAndManyLines);
            string keywordLine =
                generated
                    .Split(
                        new[] { "\r\n", "\n" },
                        StringSplitOptions.None)
                    .Single(
                        line =>
                            line.Contains(
                                "nested-exact-marker-",
                                StringComparison.Ordinal));

            Assert.Contains(
                "right-" + uniqueSuffix,
                keywordLine);
            Assert.DoesNotContain(
                "wrong-" + uniqueSuffix,
                keywordLine);
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void KeywordManyRootKeepsExactMetaIdentity()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            string uniqueSuffix =
                Guid.NewGuid().ToString("N");
            string sharedMetaValue =
                "ManyMeta-" + uniqueSuffix;
            IVertex singleMeta =
                testRoot.AddVertex(
                    null,
                    sharedMetaValue);
            IVertex manyMeta =
                testRoot.AddVertex(
                    null,
                    sharedMetaValue);
            IVertex manyRootMarker =
                testRoot.AddVertex(
                    null,
                    "$$KeywordManyRoot");
            IVertex keyword =
                testRoot.AddVertex(
                    null,
                    "many-root (?<single>) [(*(+, +)(?<many>)*)]");
            keyword.AddVertex(
                singleMeta,
                "(?<single>)");
            IEdge manyPatternEdge =
                keyword.AddVertexAndReturnEdge(
                    manyMeta,
                    "(?<many>)");
            manyPatternEdge.To.AddEdge(
                manyRootMarker,
                MinusZero.Instance.Empty);
            IVertex formalTextLanguage =
                CreateFormalTextLanguage(
                    testRoot,
                    keyword);
            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge graphRootEdge =
                graphParent.AddVertexAndReturnEdge(
                    MinusZero.Instance.Empty,
                    "Root");
            IEdge singleGraphEdge =
                graphRootEdge.To.AddVertexAndReturnEdge(
                    singleMeta,
                    "single-value");
            IEdge firstManyGraphEdge =
                graphRootEdge.To.AddVertexAndReturnEdge(
                    manyMeta,
                    "many-one");
            IEdge secondManyGraphEdge =
                graphRootEdge.To.AddVertexAndReturnEdge(
                    manyMeta,
                    "many-two");
            Graph2TextProcessing processing =
                new Graph2TextProcessing(
                    formalTextLanguage);

            IList<IEdge> matchedEdges =
                processing.MatchGraphs(
                    singleGraphEdge,
                    keyword,
                    out _);

            Assert.Equal(
                new[]
                {
                    singleGraphEdge,
                    firstManyGraphEdge,
                    secondManyGraphEdge
                },
                matchedEdges);

            string generated =
                processing.Process(
                    graphRootEdge,
                    CodeRepresentationEnum
                        .VertexAndManyLines);
            string keywordLine =
                generated
                    .Split(
                        new[] { "\r\n", "\n" },
                        StringSplitOptions.None)
                    .Single(
                        line =>
                            line.Contains(
                                "many-root",
                                StringComparison.Ordinal));

            Assert.Contains(
                "single-value",
                keywordLine);
            Assert.Contains(
                "many-one",
                keywordLine);
            Assert.Contains(
                "many-two",
                keywordLine);
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void GenerateSelectsAnyKeywordByExactIsTargetReference()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            string uniqueSuffix =
                Guid.NewGuid().ToString("N");
            IVertex anyMeta =
                testRoot.AddVertex(null, "(?<ANY>)");
            IVertex expectedType =
                testRoot.AddVertex(
                    null,
                    "SharedType-" + uniqueSuffix);
            IVertex collidingType =
                testRoot.AddVertex(
                    null,
                    expectedType.Value);
            IVertex collidingKeyword =
                testRoot.AddVertex(
                    null,
                    "colliding-type-keyword");
            IEdge collidingPattern =
                collidingKeyword.AddVertexAndReturnEdge(
                    anyMeta,
                    "(?<value>)");
            collidingPattern.To.AddEdge(
                MinusZero.Instance.Is,
                collidingType);
            IVertex exactKeyword =
                testRoot.AddVertex(
                    null,
                    "exact-type-keyword");
            IEdge exactPattern =
                exactKeyword.AddVertexAndReturnEdge(
                    anyMeta,
                    "(?<value>)");
            exactPattern.To.AddEdge(
                MinusZero.Instance.Is,
                expectedType);
            IVertex formalTextLanguage =
                CreateFormalTextLanguage(
                    testRoot,
                    collidingKeyword,
                    exactKeyword);
            IVertex graphMeta =
                testRoot.AddVertex(
                    null,
                    "GraphMeta-" + uniqueSuffix);
            IVertex graphParent =
                testRoot.AddVertex(null, "Graph");
            IEdge graphRootEdge =
                graphParent.AddVertexAndReturnEdge(
                    MinusZero.Instance.Empty,
                    "Root");
            IVertex payload =
                graphRootEdge.To.AddVertex(
                    graphMeta,
                    "payload");
            payload.AddEdge(
                MinusZero.Instance.Is,
                expectedType);
            Graph2TextProcessing processing =
                new Graph2TextProcessing(
                    formalTextLanguage);

            string generated =
                processing.Process(
                    graphRootEdge,
                    CodeRepresentationEnum
                        .VertexAndManyLines);

            Assert.Contains(
                "exact-type-keyword",
                generated);
            Assert.DoesNotContain(
                "colliding-type-keyword",
                generated);
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    [Fact]
    public void DefaultImportKeywordsStillGenerateAllForms()
    {
        IVertex testRoot = CreateTestRoot();

        try
        {
            IEdge sourceEdge =
                testRoot.AddVertexAndReturnEdge(
                    MinusZero.Instance.Empty,
                    "Source");
            string source =
                "\"ImportHost\"" +
                Environment.NewLine +
                "\timport \"named\" @System\\Lib\\Std" +
                Environment.NewLine +
                "\timport \"namedMeta\" @System\\Lib\\Std meta" +
                Environment.NewLine +
                "\timport @System\\Lib\\Std direct" +
                Environment.NewLine +
                "\timport @System\\Lib\\Std direct meta";
            IVertex parseErrors =
                MinusZero.Instance.DefaultFormalTextParser
                    .Parse(
                        sourceEdge,
                        source,
                        CodeRepresentationEnum
                            .VertexAndManyLines,
                        out _);

            Assert.True(
                parseErrors == null ||
                !parseErrors.Any(),
                parseErrors == null
                    ? "The parser did not return a root edge."
                    : string.Join(
                        Environment.NewLine,
                        parseErrors.Select(
                            edge =>
                                edge.To?.Value?.ToString() ??
                                "<error without value>")));

            string generated =
                new Graph2TextProcessing(
                    MinusZero.Instance
                        .DefaultFormalTextLanguage)
                    .Process_VertexAndManyLines(
                        sourceEdge);
            string[] generatedLines =
                generated
                    .Split(
                        new[] { "\r\n", "\n" },
                        StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Trim())
                    .ToArray();

            Assert.Contains(
                "import \"named\" @System\\Lib\\Std",
                generatedLines);
            Assert.Contains(
                "import \"namedMeta\" @System\\Lib\\Std meta",
                generatedLines);
            Assert.Contains(
                "import @System\\Lib\\Std direct",
                generatedLines);
            Assert.Contains(
                "import @System\\Lib\\Std direct meta",
                generatedLines);
        }
        finally
        {
            DeleteTestRoot(testRoot);
        }
    }

    private static Graph2TextProcessing CreateProcessing()
    {
        return new Graph2TextProcessing(
            MinusZero.Instance.DefaultFormalTextLanguage);
    }

    private static IVertex CreateFormalTextLanguage(
        IVertex owner,
        params IVertex[] keywordDefinitions)
    {
        IVertex defaultLanguage =
            MinusZero.Instance.DefaultFormalTextLanguage;
        IEdge defaultKeywordsEdge =
            GraphUtil.GetQueryOutResult(
                defaultLanguage,
                "Keywords",
                null)
            .FirstOrDefault;
        IVertex formalTextLanguage =
            owner.AddVertex(
                MinusZero.Instance.Empty,
                "IdentityLanguage-" +
                    Guid.NewGuid().ToString("N"));

        foreach (IEdge edge in
            defaultLanguage.OutEdgesRaw)
            if (!ReferenceEquals(
                edge,
                defaultKeywordsEdge))
                formalTextLanguage.AddEdge(
                    edge.Meta,
                    edge.To);

        IVertex keywords =
            formalTextLanguage.AddVertex(
                defaultKeywordsEdge.Meta,
                defaultKeywordsEdge.To.Value);
        EdgeQueryResult defaultKeywordEdges =
            GraphUtil.GetQueryOutResult(
                defaultKeywordsEdge.To,
                "$Keyword",
                null);

        for (int index = 0;
            index < defaultKeywordEdges.Count;
            index++)
            keywords.AddEdge(
                defaultKeywordEdges[index].Meta,
                defaultKeywordEdges[index].To);

        IVertex keywordMeta =
            defaultKeywordEdges.FirstOrDefault.Meta;
        foreach (IVertex keywordDefinition in
            keywordDefinitions)
            keywords.AddEdge(
                keywordMeta,
                keywordDefinition);

        return formalTextLanguage;
    }

    private static IVertex CreateTestRoot()
    {
        return MinusZero.Instance.TempStore.Root.AddVertex(
            MinusZero.Instance.Empty,
            "Graph2TextKeywordIdentity-" +
                Guid.NewGuid().ToString("N"));
    }

    private static void DeleteTestRoot(
        IVertex testRoot)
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
}
