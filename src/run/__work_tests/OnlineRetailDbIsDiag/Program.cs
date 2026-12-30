using m0;
using m0.Foundation;
using m0.FormalTextLanguage;
using m0.Graph;
using m0.Store.FileSystem;
using m0.Store.Text;
using m0.ZeroTypes;
using m0_graph_test_support;

MinusZero.Instance.CommandLineParameters.NoAutostart = true;
MinusZero.Instance.DoLog = true;
MinusZero.Instance.SetUserInteraction(new NoOpUserInteraction());
MinusZero.Instance.Initialize();

Console.WriteLine("ApplicationPath=" + MinusZero.Instance.ApplicationPath);
Console.WriteLine("LogLevel=" + MinusZero.Instance.LogLevel);

IVertex modelRoot = LoadStoreRoot("OnlineRetail.m0t");
IVertex databaseRoot = LoadStoreRoot("OnlineRetailDB.m0t");
IVertex database = GraphUtil.GetQueryOutFirst(databaseRoot, null, "OnlineRetailDB");
IEdge shop = GraphUtil.GetQueryOut(database, null, "MyShop").FirstOrDefault();

Console.WriteLine("modelRoot=" + Describe(modelRoot));
Console.WriteLine("databaseRoot=" + Describe(databaseRoot));
Console.WriteLine("database=" + Describe(database));
Console.WriteLine("shopMeta=" + Describe(shop?.Meta));
Console.WriteLine("shopIs=" + Describe(GraphUtil.GetQueryOutFirst(shop?.To, "$Is", null)));

IVertex processing = MinusZero.Instance.Root.Get(
    false,
    @"System\FormalTextLanguage\ZeroCode_VertexAndManyLines");

string generatedFromStore = GenerateLikeTextStore(processing, databaseRoot);
string generatedFromDatabase = ZeroCodeProcessingHelper.Generate(
    processing,
    GraphUtil.GetQueryOut(databaseRoot, null, "OnlineRetailDB").First());

string outputDirectory = AppContext.BaseDirectory;
File.WriteAllText(Path.Combine(outputDirectory, "OnlineRetailDB.generated-from-store.m0t"), generatedFromStore ?? "");
File.WriteAllText(Path.Combine(outputDirectory, "OnlineRetailDB.generated-from-database.m0t"), generatedFromDatabase ?? "");

PrintInterestingLines("store", generatedFromStore);
PrintInterestingLines("database", generatedFromDatabase);
Console.WriteLine("log=" + Path.Combine(outputDirectory, "log.txt"));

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

static void PrintInterestingLines(string label, string generated)
{
    Console.WriteLine("---- " + label + " ----");
    if (generated == null)
    {
        Console.WriteLine("generated=null");
        return;
    }

    foreach (string line in generated.Replace("\r\n", "\n").Split('\n'))
    {
        if (line.Contains("$Is", StringComparison.Ordinal) ||
            line.Contains("MyShop", StringComparison.Ordinal) ||
            line.Contains("Shop", StringComparison.Ordinal) ||
            line.Contains("Database", StringComparison.Ordinal))
            Console.WriteLine(line);
    }
}

static string Describe(IVertex vertex)
{
    if (vertex == null)
        return "null";
    return (vertex.Value?.ToString() ?? "<null-value>") + "#" + vertex.Identifier;
}
