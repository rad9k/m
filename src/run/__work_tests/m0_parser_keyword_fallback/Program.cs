using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroCode;
using m0.ZeroTypes;
using m0_graph_test_support;

MinusZero.Instance.CommandLineParameters.NoAutostart = true;
MinusZero.Instance.DoLog = true;
MinusZero.Instance.SetUserInteraction(new NoOpUserInteraction());
MinusZero.Instance.Initialize();

void DumpLanguage(string path)
{
    IVertex language = MinusZero.Instance.Root.Get(false, path);
    IVertex keywords = language == null ? null : GraphUtil.GetQueryOutFirst(language, "Keywords", null);
    Console.WriteLine("path=" + path
        + " language=" + GraphUtil.GetStringValue(language)
        + " keywords=" + (keywords == null ? "null" : GraphUtil.GetQueryOut(keywords, "$Keyword", null).Count.ToString()));
    if (keywords == null)
        return;
    foreach (IEdge edge in GraphUtil.GetQueryOut(keywords, "$Keyword", null))
    {
        string value = GraphUtil.GetStringValue(edge.To) ?? "";
        if (value.StartsWith("enum", StringComparison.Ordinal) ||
            value.StartsWith("inherits", StringComparison.Ordinal) ||
            value.StartsWith("automata", StringComparison.Ordinal) ||
            value.StartsWith("state", StringComparison.Ordinal) ||
            value.StartsWith("transition", StringComparison.Ordinal) ||
            value.StartsWith("class", StringComparison.Ordinal))
        {
            Console.WriteLine("  keyword=" + value);
        }
    }
}

DumpLanguage(@"System\FormalTextLanguage\ZeroCode");
DumpLanguage(@"System\Meta\FormalTextLanguage\ZeroCode");
Console.WriteLine("defaultLanguage=" + GraphUtil.GetStringValue(MinusZero.Instance.DefaultFormalTextLanguage)
    + " sameAsSystemFormal=" + ReferenceEquals(
        MinusZero.Instance.DefaultFormalTextLanguage,
        MinusZero.Instance.Root.Get(false, @"System\FormalTextLanguage\ZeroCode")));

IVertex work = MinusZero.Instance.Root.Get(false, "Work") ?? MinusZero.Instance.Root;
string[] samples =
{
    "\"Root\"\r\n\tenum \"EnumBase\" {}",
    "\"Root\"\r\n\tenum \"ExceptionLevelEnum\" {\"Trace\", \"Debug\", \"Info\", \"Warning\", \"Error\", \"Fatal\"}\r\n\t\tinherits @EnumBase",
    "\"Root\"\r\n\tclass \"Edge\"\r\n\t\tinherits @EnumBase",
    "\"Root\"\r\n\tautomata \"A\"\r\n\t\tstate \"S\"\r\n\t\t\ttransition @S",
    "\"Root\"\r\n\tclass \"Edge\""
};

foreach (string parser in new[] { "original", "fast", "compiled" })
{
    foreach (string sample in samples)
    {
        IEdge host = work.AddVertexAndReturnEdge(MinusZero.Instance.Empty, "KeywordHost");
        IVertex errors = Parse(parser, host, sample);
        Console.WriteLine("parser=" + parser
            + " errors=" + (errors?.OutEdgesRaw.Count ?? -1)
            + " host=" + GraphUtil.GetStringValue(host.To)
            + " sample=" + sample.Replace("\r\n", " | "));
        DumpVertex("  ", host.To, 0);
        host.From.DeleteEdge(host);
    }
}

IVertex meta = MinusZero.Instance.Root.Get(false, @"System\Meta");
IEdge zeroTypesEdge = GraphUtil.GetQueryOutFirstEdge(meta, null, "ZeroTypes");
string zeroTypesPath = Path.GetFullPath(@"..\..\..\..\m0_zerotypes_visualiser_links\zerotypes-generated.txt");
if (zeroTypesEdge != null && File.Exists(zeroTypesPath))
{
    string parseText = File.ReadAllText(zeroTypesPath).Replace("\r\n", "\n").Replace("\n", "\r\n");
    foreach (string parser in new[] { "original", "fast", "compiled" })
    {
        IVertex errors = Parse(parser, zeroTypesEdge, parseText);
        IEdge exceptionEnum = GraphUtil.GetQueryOutFirstEdge(zeroTypesEdge.To, null, "ExceptionLevelEnum");
        IVertex inherits = exceptionEnum?.To == null ? null : GraphUtil.GetQueryOutFirst(exceptionEnum.To, "$Inherits", null);
        Console.WriteLine("zeroTypes parser=" + parser
            + " errors=" + (errors?.OutEdgesRaw.Count ?? -1)
            + " exceptionMeta=" + GraphUtil.GetStringValue(exceptionEnum?.Meta)
            + " inherits=" + GraphUtil.GetStringValue(inherits));
        if (errors?.OutEdgesRaw != null)
        {
            int shown = 0;
            foreach (IEdge errorEdge in errors.OutEdgesRaw)
            {
                Console.WriteLine("  error=" + GraphUtil.GetStringValue(errorEdge.To)
                    + " where=" + GraphUtil.GetStringValue(GraphUtil.GetQueryOutFirst(errorEdge.To, "Where", null)));
                if (++shown >= 5)
                    break;
            }
        }
    }
}

return 0;

static void DumpVertex(string indent, IVertex vertex, int depth)
{
    if (vertex?.OutEdgesRaw == null || depth > 3)
        return;
    foreach (IEdge edge in vertex.OutEdgesRaw)
    {
        string meta = GraphUtil.GetStringValue(edge.Meta) ?? "";
        if (meta is "$Is" or "$ParseRoot" or "$ParseArtefacts")
            continue;
        Console.WriteLine(indent + meta + " :: " + GraphUtil.GetStringValue(edge.To));
        if (meta is "Enum" or "Class" or "Automata" or @"Automata\State" or "$Inherits" or "EnumValue" or @"Automata\State\Transition" or "$Empty")
            DumpVertex(indent + "  ", edge.To, depth + 1);
    }
}

static IVertex Parse(string parser, IEdge edge, string text)
{
    return parser switch
    {
        "original" => new Text2GraphProcessing(MinusZero.Instance.DefaultFormalTextLanguage)
            .Process(edge, text, CodeRepresentationEnum.VertexAndManyLines, out _),
        "fast" => new Text2GraphProcessingFast(MinusZero.Instance.DefaultFormalTextLanguage)
            .Process(edge, text, CodeRepresentationEnum.VertexAndManyLines, out _),
        _ => new Text2GraphProcessingCompiled(MinusZero.Instance.DefaultFormalTextLanguage)
            .Process(edge, text, CodeRepresentationEnum.VertexAndManyLines, out _)
    };
}
