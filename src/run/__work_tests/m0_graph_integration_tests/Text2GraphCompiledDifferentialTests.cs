using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;
using m0_graph_test_support;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphCompiledDifferentialTests
{
    private static IVertex Language => MinusZero.Instance.DefaultFormalTextLanguage;
    private static IVertex Empty => MinusZero.Instance.Empty;
    private static IVertex Next => GraphUtil.GetQueryOutFirst(Language, "NextAtomEdge", null);
    private const string InvalidDeclaration = @"inherits @OnlineRetail\OnlineRetailModel\PaymentMethod";

    [Theory]
    [InlineData(CodeRepresentationEnum.VertexAndManyLines, "\"Edited\"\n\t\"New\"")]
    [InlineData(CodeRepresentationEnum.EdgeAndManyLines, "<@Class :: \"Edited\">\n\t\"New\"")]
    [InlineData(CodeRepresentationEnum.EdgeOneLine, "\"Edited\"")]
    [InlineData(CodeRepresentationEnum.ManyLinesExcludingParent, "\"New\"\n\"New\"")]
    [InlineData(CodeRepresentationEnum.LinearizedManyLines, "\"Edited\"\n\t\"New\"")]
    public void EditingMatchesReturnedEdgeAndChangesVisibleToTheCaller(CodeRepresentationEnum mode, string text)
    {
        using var pair = new ParsePair(seed: edge =>
        {
            edge.To.AddVertex(Empty, "Original");
            if (mode == CodeRepresentationEnum.ManyLinesExcludingParent)
                edge.To.AddVertex(Next, "Following");
            if (mode is CodeRepresentationEnum.EdgeOneLine or CodeRepresentationEnum.EdgeAndManyLines)
            {
                var observer = edge.From.AddVertex(Empty, "Observer");
                observer.AddEdge(MinusZero.Instance.Root.Get(false, @"System\Meta\Base\Link"), edge.To);
                observer.AddVertex(edge.To, "UsesEditedMeta");
            }
        });

        IEdge original = pair.Actual;
        IVertex following = GraphUtil.GetQueryOutFirst(original.To, "Next", null);
        pair.Parse(text, mode);

        if (mode is CodeRepresentationEnum.EdgeOneLine or CodeRepresentationEnum.EdgeAndManyLines)
        {
            var observer = GraphUtil.GetQueryOutFirst(original.From, null, "Observer");
            Assert.Same(pair.Actual.To, GraphUtil.GetQueryOutFirst(observer, "Link", null));
            Assert.Same(pair.Actual.To, GraphUtil.GetQueryOutFirstEdge(observer, null, "UsesEditedMeta").Meta);
            if (mode == CodeRepresentationEnum.EdgeOneLine)
                Assert.NotNull(GraphUtil.GetQueryOutFirst(pair.Actual.To, null, "Original"));
        }
        if (mode == CodeRepresentationEnum.ManyLinesExcludingParent)
        {
            Assert.Same(following, GraphUtil.GetQueryOutFirst(pair.Actual.To, "Next", null));
            Assert.Equal(DisposeStateEnum.Live, following.DisposedState);
            Assert.Equal(2, GraphUtil.GetQueryOutCount(pair.Actual.To, null, "New"));
        }
    }

    [Fact]
    public void LinearizedEditsKeepTheIncomingMetaAndReplaceTheInstructionSequence()
    {
        using var pair = new ParsePair(meta: Next);
        pair.Parse("A = \"0\"\nA += \"1\"\nA += \"2\"", CodeRepresentationEnum.LinearizedManyLines);
        IEdge previous = pair.Actual;
        pair.Parse("B = \"0\"\nB += \"3\"", CodeRepresentationEnum.LinearizedManyLines);
        Assert.NotSame(previous, pair.Actual);
        Assert.Same(previous.From, pair.Actual.From);
        Assert.Same(Next, pair.Actual.Meta);
        var successor = Assert.Single(GraphUtil.GetQueryOut(pair.Actual.To, "Next", null));
        Assert.Same(Next, successor.Meta);
        Assert.Empty(GraphUtil.GetQueryOut(successor.To, "Next", null));
    }

    [Fact]
    public void RepeatedImportTargetsKeepAttributeSiblingOrderAndResolvedTypes()
    {
        var text = new System.Text.StringBuilder("\"OrderRoot\"");
        for (int i = 0; i < 32; i++)
            text.Append($"\n\tattribute \"F{i}\" @Integer");

        using var pair = new ParsePair();
        pair.Parse(text.ToString());

        var children = pair.Actual.To.OutEdgesRaw;
        Assert.Equal(32, children.Count);
        IVertex integer = MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroUML\DataTypes\Integer")
            ?? MinusZero.Instance.Root.Get(false, @"System\Meta\Base\Integer");
        for (int i = 0; i < children.Count; i++)
        {
            Assert.Equal($"F{i}", children[i].To.Value?.ToString());
            IVertex type = GraphUtil.GetQueryOutFirst(children[i].To, "$EdgeTarget", null)
                ?? GraphUtil.GetQueryOutFirst(children[i].To, null, "Integer");
            Assert.NotNull(type);
            Assert.False(type is ToVertexMock);
            if (integer != null)
                Assert.Same(integer, type);
        }
    }

    [Fact]
    public void InterleavedForwardLinksAndEqualLiteralsKeepTheirOrderAndIdentity()
    {
        const string text = "\"Document\"\n" +
            "\t\"LocalField\"\n" +
            "\t\"Origin\"\n\t\t<@System\\Meta\\Base\\Link :: @LocalTarget>\n" +
            "\t\"LocalTarget\"\n" +
            "\t<@LocalField :: \"same\">\n\t<@System\\Meta\\Base\\Link :: @LocalTarget>\n" +
            "\t<@LocalField :: \"same\">\n\t<@System\\Meta\\Base\\Link :: @LocalTarget>\n" +
            "\t<@LocalField :: @System\\Meta\\Base\\$Empty>\n\t<@LocalField :: \"$Empty\">";
        using var pair = new ParsePair();
        pair.Parse(text);

        var children = pair.Actual.To.OutEdgesRaw;
        Assert.Equal(9, children.Count);
        Assert.Same(children[2].To, GraphUtil.GetQueryOutFirst(children[1].To, "Link", null));
        Assert.Same(children[2].To, children[4].To);
        Assert.Same(children[2].To, children[6].To);
        Assert.NotSame(children[4], children[6]);
        foreach (int index in new[] { 3, 5, 7, 8 })
            Assert.Same(children[0].To, children[index].Meta);
        Assert.NotSame(children[3].To, children[5].To);
        Assert.Same(Empty, children[7].To);
        Assert.NotSame(Empty, children[8].To);
    }

    [Fact]
    public void ForwardReferencesBeforeTheRootDeclarationHaveTheSameResolutionAsFast()
    {
        using var pair = new ParsePair();
        pair.Parse("\"Document\"\n\t\"Origin\"\n\t\t<@System\\Meta\\Base\\Link :: @LocalTarget>\n" +
            "\t<@System\\Meta\\Base\\Link :: @LocalTarget>\n\t<@System\\Meta\\Base\\Link :: @LocalTarget>\n\t\"LocalTarget\"");
    }

    [Theory]
    [InlineData(CodeRepresentationEnum.VertexAndManyLines)]
    [InlineData(CodeRepresentationEnum.EdgeAndManyLines)]
    [InlineData(CodeRepresentationEnum.EdgeOneLine)]
    [InlineData(CodeRepresentationEnum.ManyLinesExcludingParent)]
    [InlineData(CodeRepresentationEnum.LinearizedManyLines)]
    public void InvalidFragmentsMatchDiagnosticsAndReplacementIncludingSyntheticParents(CodeRepresentationEnum mode)
    {
        using var pair = new ParsePair();
        pair.Parse(InvalidDeclaration, mode, expectErrors: true);
    }

    [Theory]
    [InlineData("\"unterminated")]
    [InlineData("'unfinished identifier")]
    [InlineData("<@Class :: >")]
    [InlineData("< :: \"anonymous\">")]
    public void TruncatedInputPreservesPreviousChildrenAndTheNextEditRecovers(string invalid)
    {
        using var pair = new ParsePair();
        pair.Parse("\"Document\"\n\t\"First\"");
        var saved = Assert.Single(pair.Actual.To.OutEdgesRaw).To;
        pair.Parse(invalid, expectErrors: true);
        Assert.Same(saved, GraphUtil.GetQueryOutFirst(pair.Actual.To, null, "First"));
        pair.Parse("\"Document\"\n\t\"Other\"");
        Assert.Equal("Other", Assert.Single(pair.Actual.To.OutEdgesRaw).To.Value);
    }

    [Fact]
    public void MultipleErrorsKeepPartialParseAndOrderedLocationsUntilCorrected()
    {
        using var pair = new ParsePair();
        string text = $"\"Root\"\n\t\"Before\"\n\t{InvalidDeclaration}\n\t\"Between\"\n\t{InvalidDeclaration}";
        var errors = pair.Parse(text, expectErrors: true);
        Assert.NotNull(GraphUtil.GetQueryOutFirst(pair.Actual.To, "$ParseRoot", null));
        Assert.Equal(2, errors.OutEdgesRaw.Count);
        Assert.All(errors.OutEdgesRaw, error =>
        {
            Assert.NotNull(GraphUtil.GetQueryOutFirst(error.To, "Where", null));
            Assert.NotNull(GraphUtil.GetQueryOutFirst(error.To, "What", "SYNTAX ERROR"));
            Assert.NotNull(GraphUtil.GetQueryOutFirst(error.To, "Type", "Error"));
        });
        pair.Parse(text.Replace(InvalidDeclaration, "\"Fixed\""));
        Assert.Null(GraphUtil.GetQueryOutFirst(pair.Actual.To, "$ParseRoot", null));
        Assert.Null(GraphUtil.GetQueryOutFirst(pair.Actual.To, "$ParseArtefacts", null));
        Assert.Equal(2, GraphUtil.GetQueryOutCount(pair.Actual.To, null, "Fixed"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t")]
    [InlineData("\r\n\t\r\n")]
    [InlineData(@"\")]
    [InlineData("BaseEdge:")]
    [InlineData(@"BaseEdge:\")]
    [InlineData(@"BaseEdge:\To:")]
    [InlineData(@"BaseEdge:\To:\")]
    [InlineData(@"BaseEdge:\{To:}")]
    [InlineData(@"SelectedEdges:\{$Is:Edge}")]
    [InlineData(@"SelectedEdges:\{$Is:Missing}")]
    public void ExecutedVisualiserQueriesMatchLegacyTargetsInOrder(string query)
    {
        var runtime = MinusZero.Instance;
        using var metas = runtime.CreateTempVertex();
        using var source = runtime.CreateTempVertex();
        var baseEdge = source.AddVertex(metas.AddVertex(Empty, "BaseEdge"), "");
        var to = metas.AddVertex(Empty, "To");
        var target = baseEdge.AddVertex(to, "Target");
        target.AddVertex(Empty, "Row");
        target.AddVertex(Empty, "Row");
        target.AddVertex(to, "Nested");
        source.AddVertex(metas.AddVertex(Empty, "Scale"), "100");
        var selected = source.AddVertex(metas.AddVertex(Empty, "SelectedEdges"), "");
        var isMeta = metas.AddVertex(Empty, "$Is");
        selected.AddVertex(Empty, "Item").AddVertex(isMeta, "Edge");
        selected.AddVertex(Empty, "Item").AddVertex(isMeta, "Other");
        selected.AddVertex(Empty, "Item").AddVertex(isMeta, "Edge");

        using var legacy = runtime.CreateTempVertex();
        using var fast = runtime.CreateTempVertex();
        using var compiled = runtime.CreateTempVertex();
        const CodeRepresentationEnum mode = CodeRepresentationEnum.VertexAndManyLines;
        // The legacy parser can return null for the empty scope. Execute its expression
        // directly, bypassing both the runtime's default parser and the string query cache.
        bool blank = string.IsNullOrWhiteSpace(query);
        var legacyErrors = new Text2GraphProcessing(Language)
            .Process(new EdgeBase(null, null, legacy), blank ? "" : query, mode, out _);
        if (!blank)
            Assert.NotNull(legacyErrors);
        if (legacyErrors != null)
            Assert.Empty(legacyErrors.OutEdgesRaw);

        var fastErrors = new Text2GraphProcessingFast(Language)
            .Process(new EdgeBase(null, null, fast), query, mode, out var fastReplacement);
        var compiledErrors = new Text2GraphProcessingCompiled(Language)
            .Process(new EdgeBase(null, null, compiled), query, mode, out var compiledReplacement);
        Assert.Null(fastReplacement);
        Assert.Null(compiledReplacement);
        Assert.NotNull(fastErrors);
        Assert.NotNull(compiledErrors);
        Assert.Empty(fastErrors.OutEdgesRaw);
        Assert.Empty(compiledErrors.OutEdgesRaw);
        new GraphComparison().Vertex(fast, compiled, "query");
        if (blank)
            Assert.Equal("Query", Assert.Single(compiled.OutEdgesRaw).To.Value);

        var expected = source.GetAll(false, legacy).ToArray();
        if (blank)
            Assert.Equal(source.OutEdgesRaw.Count, expected.Length);
        if (query == @"SelectedEdges:\{$Is:Edge}")
            Assert.Equal(2, expected.Length);
        if (query == @"SelectedEdges:\{$Is:Missing}")
            Assert.Empty(expected);
        foreach (var expression in new[] { fast, compiled })
        {
            var results = source.GetAll(false, expression).ToArray();
            Assert.Equal(expected.Length, results.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Same(expected[i].Meta, results[i].Meta);
                Assert.Same(expected[i].To, results[i].To);
            }
        }
    }

    [Theory]
    [InlineData(Graph2TextSample.ChordProgressionGenerator)]
    [InlineData(Graph2TextSample.HarmonyMelodyTimeGenerator)]
    [InlineData(Graph2TextSample.SimpleTransformer)]
    public void GeneratorSamplesMatchBeforeAndAfterRendering(Graph2TextSample sample)
    {
        const CodeRepresentationEnum mode = CodeRepresentationEnum.LinearizedManyLines;
        using var pair = new ParsePair();
        pair.Parse(ReadGenerator(sample), mode);
        Assert.Equal("STORE", pair.Actual.To.Value);
        Assert.NotNull(GraphUtil.GetQueryOutFirst(pair.Actual.To, "Class", sample.ToString()));
        string generated = pair.Generate(mode);
        using var roundTrip = new ParsePair();
        roundTrip.Parse(generated, mode);
        Assert.Equal(generated, roundTrip.Generate(mode));
    }

    private static string ReadGenerator(Graph2TextSample sample, [System.Runtime.CompilerServices.CallerFilePath] string caller = "") =>
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(caller)!, "..", "..", "from_generator", $"{sample}.txt"));

    [Fact]
    public void WorkloadPreservesEveryProgramAndItsRenderedInstructions()
    {
        using var pair = new ParsePair();
        pair.Parse(ZeroCodePerformanceWorkload.Source, CodeRepresentationEnum.LinearizedManyLines);
        Assert.Equal(ZeroCodePerformanceWorkload.ProgramNames,
            pair.Actual.To.OutEdgesRaw.Select(edge => GraphUtil.GetStringValueOrNull(edge.To)));
        pair.Generate(CodeRepresentationEnum.VertexAndManyLines);
    }

    [Theory]
    [InlineData(1, "==")]
    [InlineData(3, "===")]
    [InlineData(8, "<")]
    public void RepeatedArgumentsAndNestedOperatorsMatchAcrossSameLengthEdits(int count, string comparison)
    {
        string parameters = string.Join(", ", Enumerable.Range(0, count).Select(i => $"@String \"p{i}\""));
        string expression = "p0";
        for (int i = 0; i < count; i++)
            expression = $"({expression} + \"{i}\")";
        string source = $"\"Program\"\n\tfunction \"Choose\" @String({parameters})\n" +
            $"\t\tif {expression} {comparison} \"3\"\n\t\t\treturn p0\n\t\treturn \"\"";
        using var pair = new ParsePair();
        pair.Parse(source);
        pair.Parse(source.Replace("Choose", "Select"));
        Assert.Contains($"\"p{count - 1}\"", pair.Generate(CodeRepresentationEnum.VertexAndManyLines));
    }

    [Theory]
    [InlineData("=", "\n")]
    [InlineData("+=", "\r\n")]
    [InlineData("+<", "\n")]
    public void ContinuationsBlankLinesAndEscapedLiteralsMatch(string operation, string newline)
    {
        using var pair = new ParsePair();
        pair.Parse(string.Join(newline, "\"Block\"", "\t<\"a::b\">", "", "", "\t\"quoted %\"value%\"%%\"",
            $"\tA {operation}", "\t\t\"Child\"", "\t^ \"right\"", "\tA += \"2\""));
        var heading = GraphUtil.GetQueryOutFirst(pair.Actual.To, null, "a::b");
        Assert.Equal(2, GraphUtil.GetQueryOutCount(heading, "$NewLine", null));
        Assert.NotNull(GraphUtil.GetQueryOutFirst(pair.Actual.To, null, "quoted \"value\"%"));
        pair.Generate(CodeRepresentationEnum.VertexAndManyLines);
    }

    [Fact]
    public void SyntheticClassesKeepSeparateMethodBodiesAndLocalNames()
    {
        var classes = Enumerable.Range(0, 32).Select(i =>
            $"\tclass \"Item{i}\"\n\t\tattribute \"Quantity\" @Integer\n" +
            "\t\tmethod \"Increase\" (@Integer \"amount\")\n" +
            "\t\t\tif amount > \"0\"\n\t\t\t\tQuantity = Quantity + amount");
        using var pair = new ParsePair();
        pair.Parse("\"Synthetic\"\n" + string.Join("\n", classes), CodeRepresentationEnum.LinearizedManyLines);
        Assert.Equal(32, GraphUtil.GetQueryOutCount(pair.Actual.To, "Class", null));
        Assert.NotNull(GraphUtil.GetQueryOutFirst(pair.Actual.To, "Class", "Item31"));
    }

    [Theory]
    [InlineData("create trigger \"T\" {\n\tquery \"A\"\n\tfilter \"B\"\n\tlistener \"C\"\n}")]
    [InlineData("create view {\n\tfrom query \"a\"\n\tto query \"b\"\n}")]
    [InlineData("create http mapping \"Routes\" {\n\tmapping \"GET\" \"/\" \"Home\"\n}")]
    [InlineData("A :: B {\n\tX = \"1\"\n\tY = \"2\"\n}")]
    [InlineData("A = \"1\"\nB = \"2\"\nC = A + B")]
    [InlineData("function \"Empty\" ()")]
    [InlineData(@"event:\Edge:{Meta:Scale}")]
    [InlineData(@"System\Meta\Visualiser\Class:{$Inherits:ShowesOutEdges,BaseEdgeTarget:Any}")]
    [InlineData("if (p0<> == \"1\") & (p0 == \"x\")")]
    [InlineData("new @String[\"a\", \"b\"]")]
    [InlineData("if A ==== \"1\"")]
    [InlineData("X = F[\"a\", G[\"b\", \"c\"]]")]
    [InlineData("if A == \"1\"   ")]
    public void AmbiguityAndMultilineExpressions(string text)
    {
        using var pair = new ParsePair();
        pair.Parse(text);
    }

    [Theory]
    [InlineData(73)]
    [InlineData(631)]
    [InlineData(2026)]
    public void GeneratedExpressionsMixOverlappingOperatorAndParameterPrefixes(int seed)
    {
        var random = new Random(seed);
        string[] operators = ["+", "-", "*", "/", "==", "===", "====", "!=", "<", ">", ">=", "<=", "&", "|"];
        string[] terms = ["A", "B", "\"1\"", "\"escaped %\"text%\"\"", "obj.Method[\"a\", \"b\"]", @"Parent:\Child:", "A<>"];
        string Expression(int depth) => depth == 0 ? terms[random.Next(terms.Length)] :
            $"({Expression(depth - 1)} {operators[random.Next(operators.Length)]} {Expression(random.Next(depth))})";
        var statements = Enumerable.Range(0, 30).Select(i => $"\tR{i} = {Expression(1 + random.Next(3))}");
        using var pair = new ParsePair();
        pair.Parse("\"Program\"\n" + string.Join("\n", statements));
    }

    [Theory]
    [InlineData("OnlineRetail")]
    [InlineData("OnlineRetailDB")]
    public void AllRetailEdgesMatchInMemory(string name)
    {
        // Only TextStore supports the desktop shorthand. The store tests use the
        // original files; expand it here to compare the complete temporary graphs.
        using var source = File.OpenText(ExamplePath(name));
        var processing = MinusZero.Instance.Root.Get(false, source.ReadLine());
        Assert.Same(Language, GraphUtil.GetQueryOutFirst(processing, "LanguageParameterFirst", null));
        var mode = CodeRepresentationEnumHelper.GetEnum(GraphUtil.GetQueryOutFirst(processing, "LanguageParameterSecond", null));
        const string payment = @"@OnlineRetail\OnlineRetailModel\PaymentMethod";
        const string state = @"@Start:\Examples\'OnlineRetail.m0t'\$Store:\OnlineRetail\OnlineRetailModel\OrderState\PaymentCompleted";
        string text = source.ReadToEnd().Replace("inherits " + payment, "<@$Inherits :: " + payment + ">")
            .Replace("state " + state, "<@State :: " + state + ">");
        using var pair = new ParsePair();
        pair.Parse(text, mode);
    }

    private static string ExamplePath(string name, [System.Runtime.CompilerServices.CallerFilePath] string caller = "") =>
        Path.Combine(Path.GetDirectoryName(caller)!, "..", "..", "m0_desktop", "_bin", "Examples", name + ".m0t");

    private sealed class ParsePair : IDisposable
    {
        private readonly IEdge fastHost = CreateHost();
        private readonly IEdge compiledHost = CreateHost();
        private readonly Text2GraphProcessingFast fast = new(Language);
        private readonly Text2GraphProcessingCompiled compiled = new(Language);
        private readonly GraphComparison comparison = new();
        private IEdge expected;
        public IEdge Actual { get; private set; }

        private static IEdge CreateHost() =>
            MinusZero.Instance.TempStore.Root.AddVertexAndReturnEdge(Empty, "CompiledDifferentialHost");

        public ParsePair(IVertex? meta = null, Action<IEdge>? seed = null)
        {
            expected = fastHost.To.AddVertexAndReturnEdge(meta ?? Empty, "Source");
            Actual = compiledHost.To.AddVertexAndReturnEdge(meta ?? Empty, "Source");
            seed?.Invoke(expected);
            seed?.Invoke(Actual);
            comparison.Vertex(fastHost.To, compiledHost.To, "initial");
        }

        public IVertex Parse(string text, CodeRepresentationEnum mode = CodeRepresentationEnum.VertexAndManyLines,
            bool expectErrors = false)
        {
            var errors = fast.Process(expected, text, mode, out var replacement);
            var actualErrors = compiled.Process(Actual, text, mode, out var actualReplacement);
            Assert.NotNull(errors);
            Assert.NotNull(actualErrors);
            comparison.BeginEdit();
            comparison.Vertex(errors, actualErrors, "diagnostics");
            comparison.Vertex(fastHost.To, compiledHost.To, "host");
            comparison.Edge(replacement, actualReplacement, "replacement");
            if (expectErrors)
            {
                Assert.NotEmpty(errors.OutEdgesRaw);
                if (mode is CodeRepresentationEnum.VertexAndManyLines or CodeRepresentationEnum.ManyLinesExcludingParent)
                    Assert.Same(actualErrors, GraphUtil.GetQueryOutFirst(Actual.To, "$ParseArtefacts", null));
            }
            else
            {
                Assert.Empty(errors.OutEdgesRaw);
                Assert.Equal(mode is CodeRepresentationEnum.EdgeOneLine or CodeRepresentationEnum.EdgeAndManyLines
                    or CodeRepresentationEnum.LinearizedManyLines, replacement != null);
            }
            expected = replacement ?? expected;
            Actual = actualReplacement ?? Actual;
            return actualErrors;
        }

        public string Generate(CodeRepresentationEnum mode)
        {
            var generator = new Graph2TextProcessingFast(Language);
            string text = generator.Process(expected, mode);
            Assert.False(string.IsNullOrWhiteSpace(text));
            Assert.Equal(text, generator.Process(Actual, mode));
            return text;
        }

        public void Dispose()
        {
            fastHost.From.DeleteEdge(fastHost);
            compiledHost.From.DeleteEdge(compiledHost);
        }
    }

    // Retain the bijection across edits, but revisit mutable objects on each pass.
    // Edges and vertices share one mapping, including local metas and synthetic parents.
    private sealed class GraphComparison
    {
        private readonly Dictionary<object, object> matches = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<object> matchedActual = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<object> visited = new(ReferenceEqualityComparer.Instance);

        public void BeginEdit() => visited.Clear();

        private bool Visit(object expected, object actual, string path)
        {
            Assert.Equal(expected.GetType(), actual.GetType());
            if (matches.TryGetValue(expected, out var previous))
                Assert.True(ReferenceEquals(previous, actual), $"{path}: lost shared identity.");
            else
            {
                Assert.True(matchedActual.Add(actual), $"{path}: merged distinct objects.");
                matches.Add(expected, actual);
            }
            return visited.Add(expected);
        }

        public void Vertex(IVertex expected, IVertex actual, string path)
        {
            if (!ReferenceEquals(expected.Store, MinusZero.Instance.TempStore))
            {
                Assert.True(ReferenceEquals(expected, actual), $"{path}: wrong external vertex ({expected.Value}).");
                return;
            }
            Assert.Same(expected.Store, actual.Store);
            if (!Visit(expected, actual, path))
                return;
            Assert.Equal(expected.Value?.GetType(), actual.Value?.GetType());
            Assert.True(Equals(expected.Value, actual.Value), $"{path}: expected '{expected.Value}', got '{actual.Value}'.");
            var left = expected.OutEdgesRaw;
            var right = actual.OutEdgesRaw;
            Assert.True(left.Count == right.Count, $"{path}: expected {left.Count} edges, got {right.Count}.");
            for (int i = 0; i < left.Count; i++)
                Edge(left[i], right[i], $"{path}[{i}]");
        }

        public void Edge(IEdge? expected, IEdge? actual, string path)
        {
            if (expected == null)
            {
                Assert.Null(actual);
                return;
            }
            Assert.NotNull(actual);
            if (!Visit(expected, actual, path))
                return;
            Vertex(expected.From, actual.From, path + ".From");
            Vertex(expected.Meta, actual.Meta, path + ".Meta");
            Vertex(expected.To, actual.To, path + ".To");
        }
    }
}
