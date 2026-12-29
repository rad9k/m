using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;
using m0_graph_test_support;

MinusZero.Instance.CommandLineParameters.NoAutostart = true;
MinusZero.Instance.DoLog = true;
MinusZero.Instance.SetUserInteraction(new DiagnosticUserInteraction());
MinusZero.Instance.Initialize();

IVertex meta = MinusZero.Instance.Root.Get(false, @"System\Meta");
IEdge zeroTypesEdge = GraphUtil.GetQueryOutFirstEdge(meta, null, "ZeroTypes");
if (zeroTypesEdge?.To == null)
{
    Console.WriteLine("ZeroTypes edge missing");
    return 1;
}

IVertex visualiserString = MinusZero.Instance.Root.Get(false, @"System\Meta\Visualiser\String");
IVertex atomString = GraphUtil.GetQueryOutFirst(zeroTypesEdge.To, null, "String");
IVertex liveEdit = atomString == null ? null : GraphUtil.GetQueryOutFirst(atomString, "$DefaultEditVisualiser", null);
Console.WriteLine("visualiserStore=" + visualiserString?.Store?.Identifier);
Console.WriteLine("atomStore=" + atomString?.Store?.Identifier);
Console.WriteLine("resolve tst String=" + Describe(MinusZero.Instance.Root.Get(false, @"tst\:String")));
Console.WriteLine("beforeGenerate visualiserString=" + Describe(visualiserString));
Console.WriteLine("beforeGenerate atomString=" + Describe(atomString));
Console.WriteLine("beforeGenerate edit=" + Describe(liveEdit) + " sameAsVisualiser=" + ReferenceEquals(liveEdit, visualiserString));

foreach (string childName in new[] { "String", "Integer", "Boolean", "Edge", "DateTime", "UX", "ExecutionFlow" })
{
    IEdge childEdge = GraphUtil.GetQueryOutFirstEdge(zeroTypesEdge.To, null, childName);
    string childText = childEdge == null
        ? null
        : MinusZero.Instance.DefaultFormalTextGenerator.Generate(
            childEdge,
            CodeRepresentationEnum.VertexAndManyLines);
    Console.WriteLine("childGenerate name=" + childName
        + " null=" + (childText == null)
        + " chars=" + (childText?.Length ?? -1));
    if (childText != null)
    {
        PrintVisualiserLines(childName, childText);
        if (childName == "String")
            Console.WriteLine(childText);
    }
}

IEdge generatedStringEdge = GraphUtil.GetQueryOutFirstEdge(zeroTypesEdge.To, null, "String");
string generatedStringText = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
    generatedStringEdge,
    CodeRepresentationEnum.VertexAndManyLines);
IVertex stringParseErrors = new Text2GraphProcessingCompiled(MinusZero.Instance.DefaultFormalTextLanguage)
    .Process(generatedStringEdge, generatedStringText, CodeRepresentationEnum.VertexAndManyLines, out _);
atomString = GraphUtil.GetQueryOutFirst(zeroTypesEdge.To, null, "String");
IVertex parsedStringEdit = atomString == null ? null : GraphUtil.GetQueryOutFirst(atomString, "$DefaultEditVisualiser", null);
visualiserString = MinusZero.Instance.Root.Get(false, @"System\Meta\Visualiser\String");
Console.WriteLine("stringParseErrors=" + (stringParseErrors?.OutEdgesRaw.Count ?? -1));
Console.WriteLine("afterStringParse edit=" + Describe(parsedStringEdit)
    + " sameAsVisualiser=" + ReferenceEquals(parsedStringEdit, visualiserString)
    + " sameAsAtom=" + ReferenceEquals(parsedStringEdit, atomString));

Console.WriteLine("generating");
string fastText = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
    zeroTypesEdge,
    CodeRepresentationEnum.VertexAndManyLines);
Console.WriteLine("generatedNull=" + (fastText == null));
if (fastText == null)
    return 2;
File.WriteAllText("zerotypes-fast-after.txt", fastText);
PrintVisualiserLines("fast", fastText);

string parseText = args.Length > 0 && File.Exists(args[0])
    ? File.ReadAllText(args[0])
    : fastText;
Console.WriteLine("parseSource=" + (args.Length > 0 ? args[0] : "generated-fast") + " chars=" + parseText.Length);

IVertex errors = new Text2GraphProcessingCompiled(MinusZero.Instance.DefaultFormalTextLanguage)
    .Process(zeroTypesEdge, parseText, CodeRepresentationEnum.VertexAndManyLines, out _);
Console.WriteLine("parseErrors=" + (errors?.OutEdgesRaw.Count ?? -1));
if (errors?.OutEdgesRaw != null)
{
    int shown = 0;
    foreach (IEdge errorEdge in errors.OutEdgesRaw)
    {
        Console.WriteLine("parseError=" + GraphUtil.GetStringValue(errorEdge.To)
            + " meta=" + GraphUtil.GetStringValue(errorEdge.Meta));
        if (errorEdge.To?.OutEdgesRaw != null)
            foreach (IEdge detail in errorEdge.To.OutEdgesRaw)
                Console.WriteLine("  " + GraphUtil.GetStringValue(detail.Meta) + "=" + GraphUtil.GetStringValue(detail.To));
        if (++shown >= 8)
            break;
    }
}

atomString = GraphUtil.GetQueryOutFirst(zeroTypesEdge.To, null, "String");
IVertex afterEdit = atomString == null ? null : GraphUtil.GetQueryOutFirst(atomString, "$DefaultEditVisualiser", null);
visualiserString = MinusZero.Instance.Root.Get(false, @"System\Meta\Visualiser\String");
Console.WriteLine("afterParse atomString=" + Describe(atomString));
Console.WriteLine("afterParse edit=" + Describe(afterEdit) + " sameAsVisualiser=" + ReferenceEquals(afterEdit, visualiserString));

if (afterEdit != null)
{
    try
    {
        PlatformClass.CreatePlatformObject(afterEdit, null as IVertex, null, false);
        Console.WriteLine("CreatePlatformObject succeeded");
    }
    catch (Exception ex)
    {
        Console.WriteLine("CreatePlatformObject failed: " + ex.GetType().Name + " " + ex.Message);
    }
}

return 0;

static void PrintVisualiserLines(string generator, string text)
{
    Console.WriteLine(generator + " chars=" + text.Length);
    foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
    {
        if (line.Contains("$DefaultEditVisualiser")
            || line.Contains("$DefaultViewVisualiser")
            || line.Contains("$DefaultOpenVisualiser"))
            Console.WriteLine(generator + " " + line.Trim());
    }
}

static string Describe(IVertex vertex)
{
    if (vertex == null)
        return "null";

    IVertex isVertex = GraphUtil.GetQueryOutFirst(vertex, "$Is", null);
    IVertex platform = GraphUtil.GetQueryOutFirst(vertex, "$PlatformClassName", null);
    return GraphUtil.GetStringValue(vertex)
        + " is=" + GraphUtil.GetStringValue(isVertex)
        + " platform=" + GraphUtil.GetStringValue(platform);
}

sealed class DiagnosticUserInteraction : NoOpUserInteraction
{
    public override void InteractionOutputException(IVertex exception)
    {
        Console.WriteLine("exception=" + GraphUtil.GetStringValue(exception));
        if (exception?.OutEdgesRaw == null)
            return;

        foreach (IEdge edge in exception.OutEdgesRaw)
            Console.WriteLine("  " + GraphUtil.GetStringValue(edge.Meta) + "=" + GraphUtil.GetStringValue(edge.To));
    }
}
