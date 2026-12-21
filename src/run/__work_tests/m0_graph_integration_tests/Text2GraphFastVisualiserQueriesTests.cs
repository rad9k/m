using m0;
using m0.Foundation;
using m0.Graph;
using m0.Graph.ExecutionFlow;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphFastVisualiserQueriesTests
{
    [Theory]
    [InlineData("")]
    [InlineData(@"\")]
    [InlineData("BaseEdge:")]
    [InlineData(@"BaseEdge:\")]
    [InlineData(@"BaseEdge:\To:")]
    [InlineData(@"BaseEdge:\To:\")]
    [InlineData(@"BaseEdge:\{To:}")]
    public void VisualiserQueriesReturnTheSameTargetsAsTheLegacyParser(string query)
    {
        var runtime = MinusZero.Instance;
        using var root = runtime.CreateTempVertex();
        var baseEdge = root.AddVertex(root.AddVertex(runtime.Empty, "BaseEdge"), "");
        var target = baseEdge.AddVertex(root.AddVertex(runtime.Empty, "To"), "Target");
        target.AddVertex(runtime.Empty, "Row");
        root.AddVertex(root.AddVertex(runtime.Empty, "Scale"), "100");

        using var legacy = runtime.CreateTempVertex();
        var errors = new Text2GraphProcessing(runtime.DefaultFormalTextLanguage)
            .Process(new EdgeBase(null, null, legacy), query, CodeRepresentationEnum.VertexAndManyLines, out _);
        Assert.True(errors == null || !errors.OutEdgesRaw.Any());
        var expected = root.GetAll(false, legacy);
        var actual = root.GetAll(false, query);
        Assert.NotNull(actual);
        Assert.True(expected.Select(edge => edge.To).SequenceEqual(actual.Select(edge => edge.To)),
            $"Legacy expression: {Describe(legacy)}; 'backslash' result: " +
            string.Join(", ", root.GetAll(false, @"\").Select(edge => edge.To.Value)));
    }

    [Fact]
    public void ListVisualiserListenerRecognisesParameterChangesAndRebinding()
    {
        var runtime = MinusZero.Instance;
        var rootEdge = runtime.TempStore.Root.AddVertexAndReturnEdge(runtime.Empty, "VisualiserRefreshFixture");
        var root = rootEdge.To;
        var baseEdgeMeta = root.AddVertex(runtime.Empty, "BaseEdge");
        var scaleMeta = root.AddVertex(runtime.Empty, "Scale");
        var toMeta = root.AddVertex(runtime.Empty, "To");
        var source = root.AddVertex(runtime.Empty, "Visualiser");
        var scale = source.AddVertex(scaleMeta, "100");
        var baseEdge = source.AddVertex(baseEdgeMeta, "");
        baseEdge.AddVertex(toMeta, "OldResult");
        var result = root.AddVertex(runtime.Empty, "NewResult");
        var row = result.AddVertex(runtime.Empty, "Row");

        var parameterChanges = 0;
        var resultChanges = 0;
        var listener = ExecutionFlowHelper.AddTriggerAndListener(
            source, ["", @"BaseEdge:\", @"BaseEdge:\To:\"],
            [GraphChangeFilterEnum.ValueChange, GraphChangeFilterEnum.OutputEdgeAdded, GraphChangeFilterEnum.OutputEdgeRemoved],
            "ListVisualiserFastQueryRegression", execution =>
            {
                if (ExecutionFlowHelper.IsVertexChangeOrEdgeAddedRemovedDisposedByMetaAndFrom(execution.Stack, source, "Scale"))
                    parameterChanges++;
                if (ExecutionFlowHelper.IsVertexChageOrEdgeAddedRemovedDisposedFromTo(execution.Stack, baseEdge))
                    resultChanges++;
                return execution.Stack;
            });
        var ambientTransaction = runtime.GetTopTransaction();

        try
        {
            ExecutionFlowHelper.StartTransaction();
            scale.Value = "125";
            ExecutionFlowHelper.CommitTransaction();
            Assert.Equal(1, parameterChanges);

            ExecutionFlowHelper.StartTransaction();
            baseEdge.DeleteEdge(GraphUtil.GetQueryOutFirstEdge(baseEdge, "To", null));
            baseEdge.AddEdge(toMeta, result);
            ExecutionFlowHelper.CommitTransaction();
            Assert.Equal(1, resultChanges);
            Assert.Same(row, Assert.Single(source.GetAll(false, @"BaseEdge:\To:\")).To);
        }
        finally
        {
            if (!ReferenceEquals(ambientTransaction, runtime.GetTopTransaction()))
                ExecutionFlowHelper.RollbackTransaction();
            GraphChangeTrigger.RemoveListener(listener);
            rootEdge.From.DeleteEdge(rootEdge);
        }
    }

    private static string Describe(IVertex vertex, int depth = 0) => depth >= 3 ? "" :
        string.Join(", ", vertex.OutEdgesRaw.Select(edge =>
            $"{edge.Meta.Value}:{edge.To.Value} [{Describe(edge.To, depth + 1)}]"));
}
