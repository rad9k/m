using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class ZeroTypesVisualiserLinkTests
{
    [Theory]
    [InlineData("String")]
    [InlineData("Integer")]
    [InlineData("Boolean")]
    [InlineData("Edge")]
    public void GeneratingZeroTypesChildKeepsVisualiserLinksDistinctFromTypes(string childName)
    {
        IEdge childEdge = GetZeroTypesChildEdge(childName);
        string text = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
            childEdge,
            CodeRepresentationEnum.VertexAndManyLines);

        Assert.False(string.IsNullOrWhiteSpace(text));
        Assert.DoesNotContain("<@$DefaultEditVisualiser :: @" + childName + ">", text);
        Assert.DoesNotContain("<@$DefaultViewVisualiser :: @" + childName + ">", text);
        Assert.Contains("Visualiser", text);
    }

    [Fact]
    public void ReparsingGeneratedStringKeepsVisualiserTarget()
    {
        IEdge stringEdge = GetZeroTypesChildEdge("String");
        string text = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
            stringEdge,
            CodeRepresentationEnum.VertexAndManyLines);
        Assert.False(string.IsNullOrWhiteSpace(text));

        IVertex errors = new Text2GraphProcessingCompiled(MinusZero.Instance.DefaultFormalTextLanguage)
            .Process(stringEdge, text, CodeRepresentationEnum.VertexAndManyLines, out _);
        Assert.NotNull(errors);
        Assert.Empty(errors.OutEdgesRaw);

        IVertex visualiserString = MinusZero.Instance.Root.Get(false, @"System\Meta\Visualiser\String");
        IVertex editVisualiser = GraphUtil.GetQueryOutFirst(stringEdge.To, "$DefaultEditVisualiser", null);
        Assert.Same(visualiserString, editVisualiser);
        Assert.NotNull(GraphUtil.GetQueryOutFirst(editVisualiser, "$PlatformClassName", null));
        Assert.NotNull(editVisualiser.Get(false, "$Is:Class"));
    }

    [Fact]
    public void ReparsingGeneratedDateTimeKeepsIntegerEdgeTargets()
    {
        IEdge dateTimeEdge = GetZeroTypesChildEdge("DateTime");
        string text = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
            dateTimeEdge,
            CodeRepresentationEnum.VertexAndManyLines);
        Assert.False(string.IsNullOrWhiteSpace(text));
        Assert.Contains("@Integer", text);

        IVertex errors = new Text2GraphProcessingCompiled(MinusZero.Instance.DefaultFormalTextLanguage)
            .Process(dateTimeEdge, text, CodeRepresentationEnum.VertexAndManyLines, out _);
        Assert.NotNull(errors);
        Assert.Empty(errors.OutEdgesRaw);

        IVertex year = GraphUtil.GetQueryOutFirst(dateTimeEdge.To, null, "Year");
        IVertex yearTarget = GraphUtil.GetQueryOutFirst(year, "$EdgeTarget", null);
        IVertex atomInteger = MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroTypes\Integer");
        Assert.Same(atomInteger, yearTarget);
    }

    static IEdge GetZeroTypesChildEdge(string childName)
    {
        IVertex zeroTypes = MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroTypes");
        IEdge childEdge = GraphUtil.GetQueryOutFirstEdge(zeroTypes, null, childName);
        Assert.NotNull(childEdge);
        return childEdge;
    }
}
