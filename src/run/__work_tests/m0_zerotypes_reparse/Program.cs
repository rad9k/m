using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;
using m0_graph_test_support;

var runtime = MinusZero.Instance;
runtime.DoLog = true;
runtime.SetUserInteraction(new NoOpUserInteraction());
runtime.Initialize();
runtime.LogLevel = 1;

string parser = args.Length > 0 ? args[0] : "compiled";
IVertex meta = runtime.Root.Get(false, @"System\Meta")
    ?? throw new InvalidOperationException("Missing System\\Meta.");
IEdge edge = GraphUtil.GetQueryOutFirstEdge(meta, null, "ZeroTypes")
    ?? throw new InvalidOperationException("Missing ZeroTypes.");

string before = runtime.DefaultFormalTextGenerator.Generate(edge, CodeRepresentationEnum.VertexAndManyLines);
File.WriteAllText("zerotypes-before.txt", before);
Console.WriteLine($"generatedBefore chars={before.Length} linkNotFound={before.Contains("LINK NOT FOUND")}");
Console.WriteLine("GetOutEdges before=" + DescribeGetOutEdges(edge.To));

IVertex errors;
if (parser == "original")
    errors = new Text2GraphProcessing(runtime.DefaultFormalTextLanguage)
        .Process(edge, before, CodeRepresentationEnum.VertexAndManyLines, out _);
else if (parser == "fast")
    errors = new Text2GraphProcessingFast(runtime.DefaultFormalTextLanguage)
        .Process(edge, before, CodeRepresentationEnum.VertexAndManyLines, out _);
else
    errors = new Text2GraphProcessingCompiled(runtime.DefaultFormalTextLanguage)
        .Process(edge, before, CodeRepresentationEnum.VertexAndManyLines, out _);

Console.WriteLine($"parser={parser} errors={errors?.OutEdgesRaw.Count ?? -1}");
if (errors?.OutEdgesRaw != null)
{
    foreach (IEdge errorEdge in errors.OutEdgesRaw.Take(12))
    {
        Console.WriteLine(
            "error where=" + GraphUtil.GetStringValue(GraphUtil.GetQueryOutFirst(errorEdge.To, "Where", null)) +
            " what=" + GraphUtil.GetStringValue(GraphUtil.GetQueryOutFirst(errorEdge.To, "What", null)));
    }
}

string after = runtime.DefaultFormalTextGenerator.Generate(edge, CodeRepresentationEnum.VertexAndManyLines);
File.WriteAllText("zerotypes-after.txt", after);
Console.WriteLine($"generatedAfter chars={after.Length} linkNotFound={after.Contains("LINK NOT FOUND")}");
Console.WriteLine("GetOutEdges after=" + DescribeGetOutEdges(edge.To));
Console.WriteLine("Edge.From cachedSame=" + ReferenceEquals(
    m0.ZeroTypes.Edge.From_meta,
    GraphUtil.GetQueryOutFirst(GraphUtil.GetQueryOutFirst(edge.To, null, "Edge"), null, "From")));

static string DescribeGetOutEdges(IVertex zeroTypes)
{
    IVertex getOutEdges = GraphUtil.GetQueryOutFirst(
        GraphUtil.GetQueryOutFirst(
            GraphUtil.GetQueryOutFirst(zeroTypes, null, "ExecutionFlow"),
            null,
            "VertexEval"),
        null,
        "GetOutEdges");
    if (getOutEdges == null)
        return "missing";

    IEdge output = GraphUtil.GetQueryOutFirstEdge(getOutEdges, "Output", null);
    IVertex target = GraphUtil.GetQueryOutFirst(output?.To, "$VertexTarget", null)
        ?? GraphUtil.GetQueryOutFirst(output?.To, "$EdgeTarget", null);
    return "output=" + GraphUtil.GetStringValue(output?.To) +
        " target=" + GraphUtil.GetStringValue(target) +
        " edges=" + string.Join(",", getOutEdges.OutEdgesRaw.Select(e =>
            GraphUtil.GetStringValue(e.Meta) + "->" + GraphUtil.GetStringValue(e.To)));
}
