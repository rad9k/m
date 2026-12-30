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

IVertex liveAtomType = MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroUML\AtomType");
IVertex liveZeroUml = MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroUML");
IVertex language = MinusZero.Instance.DefaultFormalTextLanguage;
IVertex defaults = GraphUtil.GetQueryOutFirst(language, "DefaultImports", null);
Console.WriteLine("liveZeroUml=" + GraphUtil.GetStringValue(liveZeroUml));
Console.WriteLine("liveAtomType=" + GraphUtil.GetStringValue(liveAtomType)
    + " parentQuery=" + GraphUtil.GetStringValue(MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroUML\AtomType")));
if (defaults != null)
{
    foreach (IEdge edge in GraphUtil.GetQueryOut(defaults, "$ImportDirectMeta", null))
        Console.WriteLine("defaultDirectMeta=" + GraphUtil.GetStringValue(edge.To)
            + " sameAsLiveZeroUml=" + ReferenceEquals(edge.To, liveZeroUml));
}

IEdge stringEdgeBefore = GraphUtil.GetQueryOutFirstEdge(zeroTypesEdge.To, null, "String");
Console.WriteLine("beforeParse StringMeta=" + GraphUtil.GetStringValue(stringEdgeBefore?.Meta)
    + " metaIsLiveAtomType=" + ReferenceEquals(stringEdgeBefore?.Meta, liveAtomType));

string inputPath = args.Length > 0
    ? args[0]
    : Path.Combine(AppContext.BaseDirectory, "zerotypes-generated.txt");
if (!File.Exists(inputPath))
    inputPath = Path.GetFullPath(@"__work_tests\m0_zerotypes_visualiser_links\zerotypes-generated.txt");
string parseText = File.ReadAllText(inputPath).Replace("\r\n", "\n").Replace("\n", "\r\n");
Console.WriteLine("parseSource=" + inputPath + " chars=" + parseText.Length);

string parserName = args.Length > 1 ? args[1] : "compiled";
IVertex errors = parserName == "original"
    ? new Text2GraphProcessing(MinusZero.Instance.DefaultFormalTextLanguage)
        .Process(zeroTypesEdge, parseText, CodeRepresentationEnum.VertexAndManyLines, out _)
    : new Text2GraphProcessingCompiled(MinusZero.Instance.DefaultFormalTextLanguage)
        .Process(zeroTypesEdge, parseText, CodeRepresentationEnum.VertexAndManyLines, out _);
Console.WriteLine("parser=" + parserName);
Console.WriteLine("parseErrors=" + (errors?.OutEdgesRaw.Count ?? -1));
if (errors?.OutEdgesRaw != null)
{
    int shown = 0;
    foreach (IEdge errorEdge in errors.OutEdgesRaw)
    {
        Console.WriteLine("parseError meta=" + GraphUtil.GetStringValue(errorEdge.Meta));
        if (errorEdge.To?.OutEdgesRaw != null)
            foreach (IEdge detail in errorEdge.To.OutEdgesRaw)
                Console.WriteLine("  " + GraphUtil.GetStringValue(detail.Meta) + "=" + GraphUtil.GetStringValue(detail.To));
        if (++shown >= 8)
            break;
    }
}

liveAtomType = MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroUML\AtomType");
IEdge stringEdge = GraphUtil.GetQueryOutFirstEdge(zeroTypesEdge.To, null, "String");
IVertex stringIs = stringEdge?.To == null ? null : GraphUtil.GetQueryOutFirst(stringEdge.To, "$Is", null);
IVertex year = GraphUtil.GetQueryOutFirst(GraphUtil.GetQueryOutFirst(zeroTypesEdge.To, null, "DateTime"), null, "Year");
IVertex yearTarget = year == null ? null : GraphUtil.GetQueryOutFirst(year, "$EdgeTarget", null);
IVertex integerType = GraphUtil.GetQueryOutFirst(zeroTypesEdge.To, null, "Integer");
IVertex editVisualiser = stringEdge?.To == null
    ? null
    : GraphUtil.GetQueryOutFirst(stringEdge.To, "$DefaultEditVisualiser", null);
IVertex visualiserString = MinusZero.Instance.Root.Get(false, @"System\Meta\Visualiser\String");

Console.WriteLine("afterParse StringMeta=" + GraphUtil.GetStringValue(stringEdge?.Meta)
    + " metaIsLiveAtomType=" + ReferenceEquals(stringEdge?.Meta, liveAtomType));
Console.WriteLine("afterParse StringIs=" + GraphUtil.GetStringValue(stringIs)
    + " isIsLiveAtomType=" + ReferenceEquals(stringIs, liveAtomType));
Console.WriteLine("afterParse YearTarget=" + GraphUtil.GetStringValue(yearTarget)
    + " sameAsInteger=" + ReferenceEquals(yearTarget, integerType));
Console.WriteLine("afterParse EditVisualiser=" + GraphUtil.GetStringValue(editVisualiser)
    + " sameAsVisualiserString=" + ReferenceEquals(editVisualiser, visualiserString));

return errors?.OutEdgesRaw.Count == 0 ? 0 : 2;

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
