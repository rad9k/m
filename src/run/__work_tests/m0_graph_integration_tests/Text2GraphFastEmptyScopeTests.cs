using m0;
using m0.Foundation;
using m0.Graph;
using m0.Graph.ExecutionFlow;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphFastEmptyScopeTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" \t")]
    [InlineData("\r\n\t\r\n")]
    public void BlankQueryKeepsTheLegacyEmptyExpression(string query)
    {
        var runtime = MinusZero.Instance;
        using var actual = runtime.CreateTempVertex();
        var mode = CodeRepresentationEnum.VertexAndManyLines;
        var errors = runtime.DefaultFormalTextParser.Parse(new EdgeBase(null, null, actual), query, mode, out var replacement);
        Assert.NotNull(errors);
        Assert.Empty(errors.OutEdgesRaw);
        Assert.Null(replacement);
        Assert.Empty(actual.OutEdgesRaw);
        Assert.NotNull(actual.GetAll(false, query));
    }

    [Fact]
    public void TreeVisualiserScopeQueriesBuildWatcherIndex()
    {
        var runtime = MinusZero.Instance;
        var sourceEdge = runtime.TempStore.Root.AddVertexAndReturnEdge(runtime.Empty, "TreeVisualiser");
        IVertex source = sourceEdge.To;
        var baseEdgeMeta = runtime.Root.Get(false, @"System\Meta\ZeroTypes\HasBaseEdge\BaseEdge");
        Assert.NotNull(baseEdgeMeta);
        var baseEdge = source.AddVertex(baseEdgeMeta, "");
        var toMeta = runtime.Root.Get(false, @"System\Meta\ZeroTypes\Edge\To");
        Assert.NotNull(toMeta);
        var target = baseEdge.AddVertex(toMeta, "Target");
        var trigger = GraphChangeTrigger.AddTrigger(source, ["", @"BaseEdge:\To:"],
            [GraphChangeFilterEnum.OutputEdgeAdded], "TreeVisualiserScopeRegression");
        try
        {
            var watched = GraphChangeTriggerWatcher.GetWatchedVertexDictionary();
            Assert.Contains(watched[source], entry => ReferenceEquals(entry.triggerVertex, trigger.To));
            Assert.Contains(watched[target], entry => ReferenceEquals(entry.triggerVertex, trigger.To));
        }
        finally
        {
            source.DeleteEdge(trigger);
            sourceEdge.From.DeleteEdge(sourceEdge);
        }
    }
}
