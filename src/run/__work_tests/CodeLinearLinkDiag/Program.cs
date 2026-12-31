using m0;
using m0.Foundation;
using m0.FormalTextLanguage;
using m0.Graph;
using m0.Store.FileSystem;
using m0.Store.Text;
using m0.Util;
using m0.ZeroTypes;
using m0_graph_test_support;

MinusZero.Instance.CommandLineParameters.NoAutostart = true;
MinusZero.Instance.DoLog = true;
MinusZero.Instance.SetUserInteraction(new NoOpUserInteraction());
MinusZero.Instance.Initialize();

Console.WriteLine("ApplicationPath=" + MinusZero.Instance.ApplicationPath);
Console.WriteLine("LogLevel=" + MinusZero.Instance.LogLevel);

IVertex databaseRoot = LoadStoreRoot("OnlineRetailDB.m0t");
IVertex modelRoot = LoadStoreRoot("OnlineRetail.m0t");

Console.WriteLine("databaseRoot=" + Describe(databaseRoot));
Console.WriteLine("modelRoot=" + Describe(modelRoot));

IVertex onlineRetail = GraphUtil.GetQueryOutFirst(modelRoot, null, "OnlineRetail")
    ?? FindVertexByValue(modelRoot, "OnlineRetail");
DumpCodeLinearItems(onlineRetail ?? modelRoot);

IVertex processing = MinusZero.Instance.Root.Get(
    false,
    @"System\FormalTextLanguage\ZeroCode_VertexAndManyLines");

string generated = GenerateLikeTextStore(processing, modelRoot);
string outputDirectory = AppContext.BaseDirectory;
string generatedPath = Path.Combine(outputDirectory, "OnlineRetail.generated.m0t");
File.WriteAllText(generatedPath, generated ?? "");
Console.WriteLine("generated=" + generatedPath);

PrintInterestingLines(generated);

string logPath = Path.Combine(outputDirectory, "log.txt");
Console.WriteLine("log=" + logPath);
PrintInterestingLogLines(logPath);

static IVertex LoadStoreRoot(string fileName)
{
    string path = Path.Combine(AppContext.BaseDirectory, "Examples", fileName);
    IVertex file = FileSystemUtil.GetFileSystemVertex(path);
    if (file == null)
        throw new InvalidOperationException("Missing file vertex for " + path);

    IVertex root = GraphUtil.GetQueryOutFirst(file, "$Store", null);
    if (root?.Store is not TextStore)
        throw new InvalidOperationException("Missing TextStore for " + path);

    return root;
}

static string GenerateLikeTextStore(IVertex processing, IVertex root)
{
    var edge = new EasyEdge(MinusZero.Instance.Empty, null, root);
    return ZeroCodeProcessingHelper.Generate(processing, edge);
}

static void DumpCodeLinearItems(IVertex onlineRetail)
{
    Console.WriteLine("---- live Code LINEAR BaseEdges ----");
    if (onlineRetail == null)
    {
        Console.WriteLine("OnlineRetail missing");
        return;
    }

    foreach (IEdge codeItemEdge in FindCodeLinearItems(onlineRetail))
    {
        IVertex item = codeItemEdge.To;
        IVertex baseEdge = GraphUtil.GetQueryOutFirst(item, "BaseEdge", null);
        IVertex from = GraphUtil.GetQueryOutFirst(baseEdge, "From", null);
        IVertex meta = GraphUtil.GetQueryOutFirst(baseEdge, "Meta", null);
        IVertex to = GraphUtil.GetQueryOutFirst(baseEdge, "To", null);

        Console.WriteLine("item=" + Describe(item));
        Console.WriteLine("  From=" + Describe(from));
        Console.WriteLine("  Meta=" + Describe(meta));
        Console.WriteLine("  To=" + Describe(to));
        if (from != null)
        {
            Console.WriteLine("  From.OutEdgesRaw:");
            int count = 0;
            foreach (IEdge outgoing in from.OutEdgesRaw)
            {
                Console.WriteLine("    " + Describe(outgoing.Meta) + " -> " + Describe(outgoing.To));
                count++;
                if (count >= 8)
                    break;
            }
        }

        bool toIsFunctionType = to != null && GraphUtil.GetQueryOutCount(to, "$Is", null) >= 0
            && GeneralUtil.CompareStrings(to.Value, "Function");
        bool toLooksUnnamed = to != null && GeneralUtil.CompareStrings(to.Value, "");
        Console.WriteLine("  toLooksUnnamed=" + toLooksUnnamed + " toValueIsFunction=" + toIsFunctionType);
        if (to != null)
        {
            IVertex toIs = GraphUtil.GetQueryOutFirst(to, "$Is", null);
            Console.WriteLine("  To.$Is=" + Describe(toIs));
        }
    }
}

static IEnumerable<IEdge> FindCodeLinearItems(IVertex vertex)
{
    var pending = new Stack<IVertex>();
    var seen = new HashSet<IVertex>(ReferenceEqualityComparer.Instance);
    pending.Push(vertex);

    while (pending.Count > 0)
    {
        IVertex current = pending.Pop();
        if (current == null || !seen.Add(current))
            continue;

        foreach (IEdge edge in current.OutEdgesRaw)
        {
            if (edge.To == null)
                continue;

            if (GeneralUtil.CompareStrings(edge.Meta?.Value, "Item") ||
                GeneralUtil.CompareStrings(edge.Meta?.Value, "UXContainer") ||
                GeneralUtil.CompareStrings(edge.To.Value, "") ||
                edge.To.OutEdgesRaw.Count < 40)
                pending.Push(edge.To);

            IVertex template = GraphUtil.GetQueryOutFirst(edge.To, "UXTemplate", null);
            if (template != null &&
                (template.Value?.ToString() ?? "").IndexOf("Code LINEAR", StringComparison.Ordinal) >= 0)
                yield return edge;
        }
    }
}

static void PrintInterestingLines(string generated)
{
    Console.WriteLine("---- generated Code LINEAR links ----");
    if (generated == null)
    {
        Console.WriteLine("generated=null");
        return;
    }

    foreach (string line in generated.Replace("\r\n", "\n").Split('\n'))
    {
        if (line.Contains("DeleteAllUsers", StringComparison.Ordinal) ||
            line.Contains("CreateTestData", StringComparison.Ordinal) ||
            line.Contains("Code LINEAR", StringComparison.Ordinal) ||
            line.Contains("code linear", StringComparison.Ordinal))
            Console.WriteLine(line);
    }
}

static void PrintInterestingLogLines(string logPath)
{
    Console.WriteLine("---- diagnostic log ----");
    if (!File.Exists(logPath))
    {
        Console.WriteLine("missing log");
        return;
    }

    using FileStream logStream = new FileStream(
        logPath,
        FileMode.Open,
        FileAccess.Read,
        FileShare.ReadWrite);
    using var logReader = new StreamReader(logStream);
    while (logReader.ReadLine() is string line)
    {
        if (line.Contains("Text2GraphProcessingCompiled.Process", StringComparison.Ordinal) ||
            line.Contains("Text2GraphProcessingFast.ResolveGraphLinks", StringComparison.Ordinal) ||
            line.Contains("Text2GraphLinksFast.", StringComparison.Ordinal) ||
            line.Contains("ImportScope.Resolve", StringComparison.Ordinal) ||
            line.Contains("ZeroCodeExecuter.Get", StringComparison.Ordinal) ||
            line.Contains("From=DeleteAllUsers", StringComparison.Ordinal) ||
            line.Contains("From=CreateTestData", StringComparison.Ordinal) ||
            line.Contains("UXVisualiser.CodeLinearBaseEdge", StringComparison.Ordinal))
            Console.WriteLine(line);
    }
}

static IVertex? FindVertexByValue(IVertex root, string value)
{
    var pending = new Stack<IVertex>();
    var seen = new HashSet<IVertex>(ReferenceEqualityComparer.Instance);
    pending.Push(root);
    while (pending.Count > 0)
    {
        IVertex current = pending.Pop();
        if (current == null || !seen.Add(current))
            continue;
        if (GeneralUtil.CompareStrings(current.Value, value))
            return current;
        foreach (IEdge edge in current.OutEdgesRaw)
            if (edge.To != null)
                pending.Push(edge.To);
    }
    return null;
}

static string Describe(IVertex? vertex)
{
    if (vertex == null)
        return "null";
    return (vertex.Value?.ToString() ?? "<null-value>") + "#" + vertex.Identifier;
}
