using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroCode.Helpers;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class EmptyToEmptyMetaLinkTests
{
    public EmptyToEmptyMetaLinkTests(BootstrapFixture fixture)
    {
        _ = fixture;
    }

    [Fact]
    public void EmptyToWithEmptyMetaUsesEmptyColonSegment()
    {
        IVertex host = MinusZero.Instance.CreateTempVertex();

        try
        {
            IVertex function = host.AddVertex(MinusZero.Instance.Empty, "DeleteAllUsers");
            function.AddVertex(MinusZero.Instance.Empty, "myShop");
            IEdge bodyEdge = function.AddVertexAndReturnEdge(MinusZero.Instance.Empty, "");
            IVertex isMeta = MinusZero.Instance.Root.Get(
                false,
                @"System\Meta\Base\$Is");
            IVertex functionMeta = MinusZero.Instance.Root.Get(
                false,
                @"System\Meta\ZeroUML\Function");
            if (isMeta != null && functionMeta != null)
                function.AddEdge(isMeta, functionMeta);

            FormalTextLanguageDictinaries dictionaries =
                DictionariesForFormalTextLanguageFactory.Get(
                    MinusZero.Instance.DefaultFormalTextLanguage);

            Assert.Equal(
                "$Empty:",
                GraphUtil.GetIdentyfyingQuerySubString_MetaMode(
                    dictionaries,
                    bodyEdge));
            Assert.Equal(
                "$Empty:",
                LinkWriterFast.GetStringFromEdgesList(
                    dictionaries,
                    new List<IEdge> { bodyEdge },
                    false));
        }
        finally
        {
            host.DeleteEdgesList(host.OutEdgesRaw.ToList());
        }
    }

    [Fact]
    public void CodeLinearBaseEdgeRoundTripsToTheUnnamedBodyVertex()
    {
        IVertex? bucket = null;
        IVertex? parseParent = null;

        try
        {
            bucket = MinusZero.Instance.TempStore.Root.AddVertex(
                MinusZero.Instance.Empty,
                "EmptyToEmptyMetaLink-" + Guid.NewGuid().ToString("N"));
            IEdge hostEdge = bucket.AddVertexAndReturnEdge(
                MinusZero.Instance.Empty,
                "Host");
            IVertex host = hostEdge.To;

            IVertex functionMeta = MinusZero.Instance.Root.Get(
                false,
                @"System\Meta\ZeroUML\Function");
            IVertex isMeta = MinusZero.Instance.Root.Get(
                false,
                @"System\Meta\Base\$Is");
            IVertex function = host.AddVertex(MinusZero.Instance.Empty, "DeleteAllUsers");
            if (isMeta != null && functionMeta != null)
                function.AddEdge(isMeta, functionMeta);

            function.AddVertex(MinusZero.Instance.Empty, "myShop");
            IVertex bodyVertex = function.AddVertex(MinusZero.Instance.Empty, "");
            bodyVertex.AddVertex(MinusZero.Instance.Empty, "selectedm");

            IVertex container = host.AddVertex(MinusZero.Instance.Empty, "Diagram");
            IVertex item = container.AddVertex(MinusZero.Instance.Empty, "CodeLinear");
            IVertex baseEdgeVertex = item.AddVertex(MinusZero.Instance.Empty, "BaseEdge");
            IVertex fromMeta = host.AddVertex(MinusZero.Instance.Empty, "From");
            IVertex metaMeta = host.AddVertex(MinusZero.Instance.Empty, "Meta");
            IVertex toMeta = host.AddVertex(MinusZero.Instance.Empty, "To");
            baseEdgeVertex.AddEdge(fromMeta, function);
            baseEdgeVertex.AddEdge(metaMeta, MinusZero.Instance.Empty);
            baseEdgeVertex.AddEdge(toMeta, bodyVertex);

            string text = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
                hostEdge,
                CodeRepresentationEnum.VertexAndManyLines);

            Assert.False(string.IsNullOrWhiteSpace(text), "Generator returned empty text.");
            Assert.DoesNotContain(@"DeleteAllUsers\>", text);
            Assert.DoesNotContain("DeleteAllUsers\\" + "\r\n", text);
            Assert.True(
                text.Contains("$Empty:", StringComparison.Ordinal),
                "Generated text did not contain $Empty:." + Environment.NewLine + text);

            IVertex parsedHost = ParseSource(
                text,
                CodeRepresentationEnum.VertexAndManyLines,
                out parseParent);

            IVertex parsedFunction = GraphUtil.GetQueryOutFirst(
                parsedHost,
                null,
                "DeleteAllUsers");
            Assert.NotNull(parsedFunction);

            IVertex parsedBody = GraphUtil.GetQueryOutFirst(
                parsedFunction,
                "$Empty",
                "");
            Assert.NotNull(parsedBody);
            Assert.NotEqual("Function", parsedBody.Value?.ToString());

            IVertex parsedContainer = GraphUtil.GetQueryOutFirst(
                parsedHost,
                null,
                "Diagram");
            IVertex parsedItem = GraphUtil.GetQueryOutFirst(
                parsedContainer,
                null,
                "CodeLinear");
            IVertex parsedBaseEdge = GraphUtil.GetQueryOutFirst(
                parsedItem,
                null,
                "BaseEdge");
            IVertex parsedTo = GraphUtil.GetQueryOutFirst(
                parsedBaseEdge,
                "To",
                null);

            if (parsedTo == null)
            {
                foreach (IEdge edge in parsedBaseEdge.OutEdgesRaw)
                {
                    if (ReferenceEquals(edge.To, parsedBody))
                    {
                        parsedTo = edge.To;
                        break;
                    }
                }
            }

            Assert.True(
                parsedTo != null,
                "Parsed BaseEdge.To is missing." + Environment.NewLine + text);
            Assert.True(
                ReferenceEquals(parsedBody, parsedTo),
                "Parsed BaseEdge.To is not the unnamed body vertex. To=" +
                (parsedTo.Value ?? "<null>") +
                Environment.NewLine +
                text);
            Assert.NotSame(functionMeta, parsedTo);
        }
        finally
        {
            DeleteFromTempRoot(bucket);
            DeleteFromTempRoot(parseParent);
        }
    }

    private static void DeleteFromTempRoot(IVertex? vertex)
    {
        if (vertex == null)
            return;

        IVertex tempRoot = MinusZero.Instance.TempStore.Root;

        foreach (IEdge edge in tempRoot.OutEdgesRaw.ToList())
        {
            if (ReferenceEquals(edge.To, vertex))
                tempRoot.DeleteEdge(edge);
        }
    }

    private static IVertex ParseSource(
        string source,
        CodeRepresentationEnum codeRepresentation,
        out IVertex parseParent)
    {
        parseParent = MinusZero.Instance.TempStore.Root
            .AddVertex(
                MinusZero.Instance.Empty,
                "EmptyToEmptyMetaLinkParse-" + Guid.NewGuid().ToString("N"));
        IEdge sourceEdge = parseParent.AddVertexAndReturnEdge(
            MinusZero.Instance.Empty,
            "Source");
        IVertex parseErrors =
            MinusZero.Instance.DefaultFormalTextParser.Parse(
                sourceEdge,
                source,
                codeRepresentation,
                out IEdge parsedRootEdge);

        Assert.True(
            parseErrors == null || !parseErrors.Any(),
            parseErrors == null
                ? "The parser did not return a root edge."
                : string.Join(
                    Environment.NewLine,
                    parseErrors.Select(
                        edge => edge.To?.Value?.ToString() ??
                            "<error without value>"))
                + Environment.NewLine
                + source);
        _ = parsedRootEdge;
        return sourceEdge.To;
    }
}
