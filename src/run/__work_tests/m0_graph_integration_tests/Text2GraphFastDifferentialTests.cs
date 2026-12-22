using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;
using m0_graph_test_support;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphFastDifferentialTests
{
    private static IVertex Language => MinusZero.Instance.DefaultFormalTextLanguage;
    private static IVertex Empty => MinusZero.Instance.Empty;
    private static IVertex Next => GraphUtil.GetQueryOutFirst(Language, "NextAtomEdge", null);
    // Known syntax error in the test bootstrap, also used by Graph2TextFastSamples.
    private const string InvalidDeclaration = @"inherits @OnlineRetail\OnlineRetailModel\PaymentMethod";

    [Theory]
    [InlineData(CodeRepresentationEnum.VertexAndManyLines, "\"Edited\"\r\n\t\"Body\"")]
    [InlineData(CodeRepresentationEnum.EdgeAndManyLines, "<@Class :: \"Edited\">\r\n\t\"Body\"")]
    [InlineData(CodeRepresentationEnum.EdgeOneLine, "\"Edited\"")]
    [InlineData(CodeRepresentationEnum.ManyLinesExcludingParent, "\"Body\"\r\n\"Sibling\"")]
    [InlineData(CodeRepresentationEnum.LinearizedManyLines, "\"Edited\"\r\n\t\"Body\"")]
    public void EditingAnExistingEdgeMatchesRootReplacementAndRetainedChildren(
        CodeRepresentationEnum mode, string text)
    {
        using var pair = new ParsePair(seed: edge =>
        {
            edge.To.AddVertex(Empty, "PreviousChild");
            if (mode == CodeRepresentationEnum.ManyLinesExcludingParent)
            {
                // Keep the successor live while the parser temporarily detaches Next.
                IVertex continuation = edge.From.AddVertex(Empty, "Continuation");
                edge.To.AddEdge(Next, continuation);
            }
            if (mode is CodeRepresentationEnum.EdgeAndManyLines or CodeRepresentationEnum.EdgeOneLine)
            {
                IVertex observer = edge.From.AddVertex(Empty, "Observer");
                observer.AddEdge(MinusZero.Instance.Root.Get(false, @"System\Meta\Base\Link"), edge.To);
                observer.AddVertex(edge.To, "UsesEditedMeta");
            }
        });

        pair.Parse(text, mode);
        if (mode == CodeRepresentationEnum.EdgeOneLine)
            Assert.NotNull(GraphUtil.GetQueryOutFirst(pair.Actual.To, null, "PreviousChild"));
        if (mode == CodeRepresentationEnum.ManyLinesExcludingParent)
            Assert.Same(Next, GraphUtil.GetQueryOutFirstEdge(pair.Actual.To, "Next", "Continuation")?.Meta);
    }

    [Fact]
    public void VertexReplacementPreservesUserTriggerWithoutInstallingAViewTrigger()
    {
        var trigger = MinusZero.Instance.Root.Get(false, @"System\Meta\Base\Vertex\$GraphChangeTrigger");
        Assert.NotNull(trigger);
        using var pair = new ParsePair(seed: edge =>
        {
            var installed = edge.To.AddVertex(trigger, "UserTrigger");
            installed.AddVertex(Empty, "Payload");
        });
        pair.Parse("\"Edited\"\r\n\tA = \"1\"\r\n\tA += \"2\"");
        var triggerEdge = Assert.Single(GraphUtil.GetQueryOut(pair.Actual.To, "$GraphChangeTrigger", null));
        Assert.Same(trigger, triggerEdge.Meta);
        Assert.Equal("UserTrigger", triggerEdge.To.Value);
        Assert.Equal("Payload", Assert.Single(triggerEdge.To.OutEdgesRaw).To.Value);
    }

    [Fact]
    public void LinearizedInstructionsKeepTheOriginalNonEmptyMetaAndNextChain()
    {
        using var pair = new ParsePair(meta: Next);
        pair.Parse("A = \"1\"\r\nA += \"2\"\r\nA += \"3\"", CodeRepresentationEnum.LinearizedManyLines);
        Assert.Same(Next, pair.Actual.Meta);
        var second = GraphUtil.GetQueryOutFirstEdge(pair.Actual.To, "Next", null);
        Assert.NotNull(second);
        Assert.Same(Next, second.Meta);
        Assert.Same(Next, GraphUtil.GetQueryOutFirstEdge(second.To, "Next", null)?.Meta);
    }

    [Theory]
    [InlineData(Graph2TextSample.ChordProgressionGenerator)]
    [InlineData(Graph2TextSample.HarmonyMelodyTimeGenerator)]
    [InlineData(Graph2TextSample.SimpleTransformer)]
    public void GeneratorSampleAndItsRoundTripMatch(Graph2TextSample sample)
    {
        const CodeRepresentationEnum mode = CodeRepresentationEnum.LinearizedManyLines;
        using var pair = new ParsePair();
        pair.Parse(ReadSample(sample), mode);
        Assert.Equal("STORE", pair.Actual.To.Value);
        Assert.NotNull(GraphUtil.GetQueryOutFirst(pair.Actual.To, "Class", sample.ToString()));

        string generated = pair.Generate(mode);
        using var roundTrip = new ParsePair();
        roundTrip.Parse(generated, mode);
        Assert.Equal(generated, roundTrip.Generate(mode));
    }

    [Fact]
    public void ExecutionWorkloadMatchesTheOriginalGraphAndRenderedText()
    {
        using var pair = new ParsePair();
        pair.Parse(ZeroCodePerformanceWorkload.Source, CodeRepresentationEnum.LinearizedManyLines);
        pair.Generate(CodeRepresentationEnum.VertexAndManyLines);
    }

    [Theory]
    [InlineData("namedblock \"First\"")]
    [InlineData("function \"F\" ()")]
    [InlineData("A += \"1\"")]
    public void MixedNamedAndAnonymousBlocksPreserveInstructionOrder(string first)
    {
        using var pair = new ParsePair();
        pair.Parse($"\"Mixed\"\r\n\t{first}\r\n\tblock\r\n\t\tA = \"1\"\r\n\tblock\r\n\t\tA = \"2\"\r\n\tnamedblock \"Last\"\r\n\t\tA = \"3\"");
        pair.Generate(CodeRepresentationEnum.VertexAndManyLines);
    }

    [Fact]
    public void ForwardLinksAndLocalMetasShareTargetsWithoutMergingEqualLiterals()
    {
        const string text = "\"Root\"\r\n" +
            "\t\"Origin\"\r\n\t\t<@System\\Meta\\Base\\Link :: @LocalTarget>\r\n" +
            "\t\"LocalTarget\"\r\n\t\"LocalField\"\r\n" +
            "\t<@LocalField :: \"same\">\r\n\t<@LocalField :: \"same\">\r\n" +
            "\t<@System\\Meta\\Base\\Link :: @LocalTarget>\r\n" +
            "\t<@LocalField :: @System\\Meta\\Base\\$Empty>\r\n\t<@LocalField :: \"$Empty\">";
        using var pair = new ParsePair();
        pair.Parse(text);

        IVertex root = pair.Actual.To;
        IVertex target = GraphUtil.GetQueryOutFirst(root, null, "LocalTarget");
        IVertex origin = GraphUtil.GetQueryOutFirst(root, null, "Origin");
        Assert.NotNull(target);
        Assert.NotNull(origin);
        Assert.Same(target, GraphUtil.GetQueryOutFirst(origin, "Link", null));
        Assert.Same(target, GraphUtil.GetQueryOutFirst(root, "Link", null));
        IVertex field = GraphUtil.GetQueryOutFirst(root, null, "LocalField");
        var fields = GraphUtil.GetQueryOut(root, "LocalField", null).ToArray();
        Assert.Equal(4, fields.Length);
        Assert.All(fields, edge => Assert.Same(field, edge.Meta));
        Assert.NotSame(fields[0].To, fields[1].To);
        Assert.Same(Empty, fields[2].To);
        Assert.NotSame(Empty, fields[3].To);
    }

    [Theory]
    [InlineData("OnlineRetail")]
    [InlineData("OnlineRetailDB")]
    public void ExplicitEdgeVariantMatchesReferenceWithoutLoadedPeers(string name)
    {
        // Store tests cover the unchanged sources. Here the explicit edges isolate
        // the grammar from the legacy spellings and the separate store loader.
        using var reader = File.OpenText(ExamplePath(name));
        string header = reader.ReadLine()!;
        var processing = MinusZero.Instance.Root.Get(false, header);
        Assert.Same(Language, GraphUtil.GetQueryOutFirst(processing, "LanguageParameterFirst", null));
        var mode = CodeRepresentationEnumHelper.GetEnum(GraphUtil.GetQueryOutFirst(processing, "LanguageParameterSecond", null));
        const string payment = @"@OnlineRetail\OnlineRetailModel\PaymentMethod";
        const string state = @"@Start:\Examples\'OnlineRetail.m0t'\$Store:\OnlineRetail\OnlineRetailModel\OrderState\PaymentCompleted";
        string text = reader.ReadToEnd().Replace("inherits " + payment, "<@$Inherits :: " + payment + ">")
            .Replace("state " + state, "<@State :: " + state + ">");
        using var pair = new ParsePair();
        pair.Parse(text, mode);
        Assert.NotNull(GraphUtil.GetQueryOutFirst(pair.Actual.To, null, name));
    }

    private static string ExamplePath(string name, [System.Runtime.CompilerServices.CallerFilePath] string caller = "") =>
        Path.Combine(Path.GetDirectoryName(caller)!, "..", "..", "m0_desktop", "_bin", "Examples", name + ".m0t");

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    public void RepeatedParametersAndNestedExpressions(int count)
    {
        var arguments = string.Join(", ", Enumerable.Range(0, count).Select(i => $"@String \"p{i}\""));
        var source = "\"Program\"\r\n\tfunction \"Choose\" @String(" + arguments + ")\r\n" +
            "\t\tif (p0<> == \"1\") & (p0 == \"x\")\r\n\t\t\treturn p0\r\n\t\treturn \"\"";
        using var pair = new ParsePair();
        pair.Parse(source);
        Assert.Contains($"\"p{count - 1}\"", pair.Generate(CodeRepresentationEnum.VertexAndManyLines));
    }

    [Theory]
    [InlineData("==")]
    [InlineData("===")]
    [InlineData(">")]
    [InlineData("<")]
    public void NestedExpressionsAtDifferentDepthsAndPrefixLengths(string operation)
    {
        for (int depth = 1; depth <= 5; depth++)
        {
            string expression = "A";
            for (int n = 0; n < depth; n++)
                expression = $"({expression} + \"{n}\")";
            using var pair = new ParsePair();
            pair.Parse($"\"Code\"\r\n\tif {expression} {operation} \"3\"\r\n\t\tA += \"1\"\r\n\tA += \"2\"");
            Assert.NotNull(GraphUtil.GetQueryOutFirstEdge(pair.Actual.To.OutEdgesRaw[0].To, "Next", null));
        }
    }

    [Theory]
    [InlineData("=")]
    [InlineData("+=")]
    [InlineData("+<")]
    public void SubExpressionAndLineContinuationKeepTheirChildren(string op)
    {
        using var pair = new ParsePair();
        string continued = $"\"Block\"\r\n\tA {op}\r\n\t\t\"Child\"\r\n\t^ \"right\"\r\n\tA += \"2\"";
        string canonical = $"\"Block\"\r\n\tA {op} \"right\"\r\n\t\t\"Child\"\r\n\tA += \"2\"";
        // For '=' the legacy SUB reparse copies the entire assignment into
        // its left Query as well. The generator puts Child under the statement.
        pair.Parse(continued, referenceText: op == "=" ? canonical : continued);
        var statement = Assert.Single(pair.Actual.To.OutEdgesRaw).To;
        Assert.NotNull(GraphUtil.GetQueryOutFirst(statement, null, "Child"));
        var left = GraphUtil.GetQueryOutFirst(statement, "LeftExpression", "A");
        Assert.NotNull(left);
        Assert.Null(GraphUtil.GetQueryOutFirst(left, "RightExpression", null));
        string generated = pair.Generate(CodeRepresentationEnum.VertexAndManyLines);
        Assert.Equal(canonical, generated.TrimEnd());
        using var roundTrip = new ParsePair();
        roundTrip.Parse(generated);
        new GraphComparison().Vertex(pair.Actual.To, roundTrip.Actual.To, "continued");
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
        for (int i = 0; i < children.Count; i++)
        {
            Assert.Equal($"F{i}", children[i].To.Value?.ToString());
            Assert.DoesNotContain(children[i].To.OutEdgesRaw, e => e.To is ToVertexMock);
        }
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void NestedKeywordsAndBlankLinesMatchForEachLineEnding(string newline)
    {
        string text = string.Join(newline,
            "\"Program\"", "\t\"Heading\"", "", "", "\tvariable \"A\" @Integer",
            "\tA = \"0\"", "", "\twhile A < \"5\"", "\t\tif (A + \"1\") == \"3\"",
            "\t\t\tA += \"1\"", "\t\tA = A + \"1\"", "", "\t\"End\"");
        using var pair = new ParsePair();
        // Adjacent LF characters are separate line breaks. The legacy scanner merges
        // them, so use its CRLF input as the reference for both encodings.
        pair.Parse(text, referenceText: text.ReplaceLineEndings("\r\n"));
        IVertex heading = GraphUtil.GetQueryOutFirst(pair.Actual.To, null, "Heading");
        Assert.Equal(2, GraphUtil.GetQueryOutCount(heading, "$NewLine", null));
    }

    [Theory]
    [InlineData(17)]
    [InlineData(103)]
    [InlineData(2026)]
    public void GeneratedTreesAndSyntaxErrorsMatchIncludingPartialParseAndDiagnostics(int seed)
    {
        var random = new Random(seed);
        string[] values = ["", "same", "same", "001", "True", "zażółć", "if", "a b"];
        var lines = new List<string> { $"\"Root{seed}\"" };
        int depth = 0;
        for (int i = 0; i < 32; i++)
        {
            depth = random.Next(1, Math.Min(depth + 1, 5) + 1);
            lines.Add(new string('\t', depth) + $"\"{values[random.Next(values.Length)]}\"");
        }

        using var valid = new ParsePair();
        valid.Parse(string.Join("\r\n", lines));
        Assert.NotEmpty(valid.Actual.To.OutEdgesRaw);
        using var roundTrip = new ParsePair();
        roundTrip.Parse(valid.Generate(CodeRepresentationEnum.VertexAndManyLines));
        new GraphComparison().Vertex(valid.Actual.To, roundTrip.Actual.To, "roundTrip");

        foreach (int index in new[] { random.Next(2, 15), random.Next(18, 30) })
            lines[index] = lines[index][..lines[index].IndexOf('"')] + InvalidDeclaration;
        using var invalid = new ParsePair();
        invalid.Parse(string.Join("\r\n", lines), expectErrors: true);
        IVertex errors = GraphUtil.GetQueryOutFirst(invalid.Actual.To, "$ParseArtefacts", null);
        Assert.NotNull(errors);
        Assert.NotNull(GraphUtil.GetQueryOutFirst(invalid.Actual.To, "$ParseRoot", null));
        Assert.Equal(2, errors.OutEdgesRaw.Count);
        Assert.All(errors.OutEdgesRaw, error =>
        {
            Assert.NotNull(GraphUtil.GetQueryOutFirst(error.To, "Where", null));
            Assert.NotNull(GraphUtil.GetQueryOutFirst(error.To, "What", "SYNTAX ERROR"));
            Assert.NotNull(GraphUtil.GetQueryOutFirst(error.To, "Type", "Error"));
        });
    }

    [Theory]
    [InlineData(CodeRepresentationEnum.EdgeOneLine)]
    [InlineData(CodeRepresentationEnum.EdgeAndManyLines)]
    [InlineData(CodeRepresentationEnum.ManyLinesExcludingParent)]
    [InlineData(CodeRepresentationEnum.LinearizedManyLines)]
    public void InvalidFragmentMatchesDiagnosticsAndReturnedEdge(CodeRepresentationEnum mode)
    {
        using var pair = new ParsePair();
        pair.Parse(InvalidDeclaration, mode, expectErrors: true);
    }

    [Fact]
    public void RepeatedEditsRecoverFromErrorsAndReplaceSameLengthTokens()
    {
        using var pair = new ParsePair();
        pair.Parse("\"Document\"\r\n\t\"First\"");
        pair.Parse("\"Document\"\r\n\t\"Other\"");
        pair.Parse("\"Document\"\r\n\t" + InvalidDeclaration, expectErrors: true);
        pair.Parse("\"Document\"\r\n\t\"Other\"\r\n\t\"First\"");
        pair.Parse("\"Document\"\r\n\t\"Other\"\r\n\t\"First\"");
        Assert.Null(GraphUtil.GetQueryOutFirst(pair.Actual.To, "$ParseArtefacts", null));
        Assert.Null(GraphUtil.GetQueryOutFirst(pair.Actual.To, "$ParseRoot", null));
        Assert.Equal("Other", pair.Actual.To.OutEdgesRaw[0].To.Value);
    }

    private static string ReadSample(Graph2TextSample sample)
    {
        foreach (string start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
            for (DirectoryInfo? directory = new(start); directory != null; directory = directory.Parent)
            {
                string path = Path.Combine(directory.FullName, "from_generator", $"{sample}.txt");
                if (File.Exists(path))
                    return File.ReadAllText(path);
            }
        throw new FileNotFoundException($"Cannot locate from_generator/{sample}.txt.");
    }

    private sealed class ParsePair : IDisposable
    {
        private readonly IEdge originalHost = CreateHost();
        private readonly IEdge fastHost = CreateHost();
        private readonly Text2GraphProcessingFast fast = new(Language);
        private readonly GraphComparison comparison = new();
        private IEdge expected;
        public IEdge Actual { get; private set; }

        private static IEdge CreateHost() =>
            MinusZero.Instance.TempStore.Root.AddVertexAndReturnEdge(Empty, "DifferentialHost");

        public ParsePair(IVertex? meta = null, Action<IEdge>? seed = null)
        {
            expected = originalHost.To.AddVertexAndReturnEdge(meta ?? Empty, "Source");
            Actual = fastHost.To.AddVertexAndReturnEdge(meta ?? Empty, "Source");
            seed?.Invoke(expected);
            seed?.Invoke(Actual);
            comparison.Vertex(originalHost.To, fastHost.To, "initial");
        }

        public void Parse(string text, CodeRepresentationEnum mode = CodeRepresentationEnum.VertexAndManyLines,
            bool expectErrors = false, string? referenceText = null)
        {
            // ZeroCodeEngine creates a fresh reference parser for each edit. Reuse the fast one.
            IVertex errors = new Text2GraphProcessing(Language).Process(expected, referenceText ?? text, mode, out IEdge replacement);
            IVertex fastErrors = fast.Process(Actual, text, mode, out IEdge fastReplacement);
            Assert.NotNull(errors);
            Assert.NotNull(fastErrors);
            comparison.BeginEdit();
            comparison.Vertex(errors, fastErrors, "errors");
            comparison.Vertex(originalHost.To, fastHost.To, "host");
            comparison.Edge(replacement, fastReplacement, "rootEdge_new");
            if (expectErrors)
            {
                Assert.NotEmpty(errors.OutEdgesRaw);
                if (mode is CodeRepresentationEnum.VertexAndManyLines or CodeRepresentationEnum.ManyLinesExcludingParent)
                    Assert.Same(errors, GraphUtil.GetQueryOutFirst(expected.To, "$ParseArtefacts", null));
            }
            else
            {
                Assert.Empty(errors.OutEdgesRaw);
                Assert.Equal(mode is CodeRepresentationEnum.EdgeOneLine or CodeRepresentationEnum.EdgeAndManyLines
                    or CodeRepresentationEnum.LinearizedManyLines, replacement != null);
            }
            expected = replacement ?? expected;
            Actual = fastReplacement ?? Actual;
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
            originalHost.From.DeleteEdge(originalHost);
            fastHost.From.DeleteEdge(fastHost);
        }
    }

    // Keep the bijection across edits, but revisit mutable objects on every pass.
    // The same maps cover local metas, links, errors, the caller's host and synthetic parents.
    private sealed class GraphComparison
    {
        private readonly Dictionary<object, object> matches = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<object> matchedActual = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<object> visited = new(ReferenceEqualityComparer.Instance);

        public void BeginEdit() => visited.Clear();

        private bool Visit(object expected, object actual, string path)
        {
            Assert.Equal(expected.GetType(), actual.GetType());
            if (matches.TryGetValue(expected, out object? previous))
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
            if (left.Count != right.Count)
            {
                static string Describe(IEnumerable<IEdge> edges) => string.Join(", ",
                    edges.Select(edge => $"{edge.Meta.Value}->{edge.To.Value}"));
                Assert.Fail($"{path}: expected [{Describe(left)}], got [{Describe(right)}].");
            }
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
