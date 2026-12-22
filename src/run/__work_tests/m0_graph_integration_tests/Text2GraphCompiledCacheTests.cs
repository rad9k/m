using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphCompiledCacheTests
{
    [Fact]
    public void ChangingNestedKeywordRequiresInvalidationAndReusesNewProgramAcrossInstances()
    {
        var runtime = MinusZero.Instance;
        var source = runtime.DefaultFormalTextLanguage;
        var keywords = GraphUtil.GetQueryOutFirstEdge(source, "Keywords", null);
        var block = GraphUtil.GetQueryOutFirstEdge(keywords.To, "$Keyword", "block");
        Assert.NotNull(block);
        var host = runtime.TempStore.Root.AddVertexAndReturnEdge(runtime.Empty, "CompiledLanguageFixture");
        var language = host.To;
        foreach (var edge in source.OutEdgesRaw)
            if (!ReferenceEquals(edge, keywords)) language.AddEdge(edge.Meta, edge.To);
        var definitions = language.AddVertex(keywords.Meta, "Keywords");
        var rule = definitions.AddVertex(block.Meta, "beginOne");
        foreach (var edge in block.To.OutEdgesRaw) rule.AddEdge(edge.Meta, edge.To);
        try
        {
            var first = new Text2GraphProcessingCompiled(language);
            var second = new Text2GraphProcessingCompiled(language);
            var initial = first.Prepare();
            Assert.Same(initial, second.Prepare());
            Assert.NotSame(initial, new Text2GraphProcessingCompiled(source).Prepare());

            void Parse(string text, bool valid)
            {
                using var result = runtime.CreateTempVertex();
                var errors = first.Process(new EdgeBase(null, null, result), text,
                    CodeRepresentationEnum.VertexAndManyLines, out _);
                Assert.NotNull(errors);
                Assert.Equal(valid, errors.OutEdgesRaw.Count == 0);
                if (valid) Assert.True(first.LastRuleInvocations > 0);
            }

            Parse("beginOne", true);
            rule.Value = "beginTwo";
            Assert.Same(initial, first.Prepare());
            Text2GraphProcessingCompiled.Invalidate(language);
            var updated = second.Prepare();
            Assert.NotSame(initial, updated);
            Assert.NotSame(initial.Index, updated.Index);
            Assert.Same(updated, first.Prepare());
            Parse("beginTwo", true);
            Parse("beginOne", false);
        }
        finally
        {
            Text2GraphProcessingCompiled.Invalidate(language);
            host.From.DeleteEdge(host);
        }
    }
}
