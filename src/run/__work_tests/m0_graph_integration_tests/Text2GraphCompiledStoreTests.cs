using System.Runtime.CompilerServices;
using m0;
using m0.Foundation;
using m0.Graph;
using m0.Store.FileSystem;
using m0.Store.Text;
using m0.ZeroCode;
using m0.ZeroTypes;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphCompiledStoreTests
{
    private const string ModelFile = "OnlineRetail.m0t";
    private const string DatabaseFile = "OnlineRetailDB.m0t";
    private const string ExamplesPath = "Start:/Examples";

    public Text2GraphCompiledStoreTests(BootstrapFixture fixture)
    {
        _ = fixture;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompiledOnlineRetailLinksResolveInEitherOrder(bool databaseFirst)
    {
        using var files = new IsolatedStart();
        files.CreateEmptyStores();
        IVertex first = ParseExample(databaseFirst ? DatabaseFile : ModelFile);
        IVertex second = ParseExample(databaseFirst ? ModelFile : DatabaseFile);

        IVertex modelRoot = databaseFirst ? second : first;
        IVertex databaseRoot = databaseFirst ? first : second;
        IVertex system = Child(modelRoot, "OnlineRetail");
        IVertex model = Child(system, "OnlineRetailModel");
        IVertex backend = Child(system, "BackendService");
        IVertex database = Child(databaseRoot, "OnlineRetailDB");

        // The docker bootstrap doesn't include the desktop Structure package.
        // Check both ends by identity even when the ReadWrite and Model metas are absent.
        Assert.Same(database, Child(backend, "OnlineRetailDB"));
        Assert.Same(model, Child(database, "OnlineRetailModel"));
        foreach (string packageName in new[] { "Maintenance", "FrontendService" })
        {
            IVertex package = Child(backend, packageName);
            Assert.Same(database, SingleEdge(package, "$ImportDirectMeta", "OnlineRetailDB").To);
            Assert.Same(model, SingleEdge(package, "$ImportDirectMeta", "OnlineRetailModel").To);
        }

        IEdge shop = SingleEdge(database, null, "MyShop");
        Assert.Same(Child(model, "Shop"), shop.Meta);
        Assert.Same(shop.Meta, SingleEdge(shop.To, "$Is").To);
        Assert.Contains(shop.To.InEdgesRaw, edge => ReferenceEquals(edge.From.Store, modelRoot.Store));

        IVertex user = SingleEdge(shop.To, "User").To;
        IVertex order = SingleEdge(user, "Order").To;
        IEdge state = SingleEdge(order, "State");
        Assert.Same(Child(Child(model, "Order"), "State"), state.Meta);
        Assert.Same(Child(Child(model, "OrderState"), "PaymentCompleted"), state.To);
        Assert.Same(SingleEdge(user, "Address").To, SingleEdge(order, "Address").To);

        var categories = GraphUtil.GetQueryOut(shop.To, "Category", null);
        Assert.Equal(3, categories.Count);
        var products = categories.Select(category => GraphUtil.GetQueryOut(category.To, "Product", null)).ToArray();
        Assert.Equal(25, products.Sum(group => group.Count));
        IVertex productType = Child(model, "Product");
        Assert.All(products.SelectMany(group => group), product =>
        {
            Assert.Same(productType, product.Meta);
            Assert.Same(productType, SingleEdge(product.To, "$Is").To);
        });
        var orderedProducts = GraphUtil.GetQueryOut(order, "Product", null);
        Assert.Equal(2, orderedProducts.Count);
        Assert.Same(products[0][2].To, orderedProducts[0].To);
        Assert.Same(products[2][1].To, orderedProducts[1].To);
    }

    private static IVertex ParseExample(string name, [CallerFilePath] string testPath = "")
    {
        string source = Path.Combine(Path.GetDirectoryName(testPath)!, "..", "..",
            "m0_desktop", "_bin", "Examples", name);
        using var reader = File.OpenText(source);
        Assert.Equal(@"System\FormalTextLanguage\ZeroCode_VertexAndManyLines", reader.ReadLine());

        string identifier = $"{ExamplesPath}/{name}";
        IVertex file = FileSystemUtil.GetFileSystemVertex(identifier);
        IVertex root = SingleEdge(file, "$Store").To;
        var store = Assert.IsType<TextStore>(root.Store);
        Assert.Equal(identifier, store.Identifier);
        Assert.Same(store.Root, root);
        Assert.Empty(root.OutEdgesRaw);

        var parser = new Text2GraphProcessingCompiled(MinusZero.Instance.DefaultFormalTextLanguage);
        IVertex errors = parser.Process(new EdgeBase(null, null, root), reader.ReadToEnd(),
            CodeRepresentationEnum.VertexAndManyLines, out _);
        Assert.True(parser.LastRuleInvocations > 0, $"{name} did not invoke the generated recognizer.");
        Assert.NotNull(errors);
        Assert.Empty(errors.OutEdgesRaw);
        Assert.Empty(GraphUtil.GetQueryOut(root, "$ParseArtefacts", null));

        // Direct parsing bypasses the shared deferred-link retry at the end of TextStore.Load.
        Text2GraphProcessingFast.RetryAllDeferredVertexLinks();
        return root;
    }

    private static IVertex Child(IVertex parent, string name) => SingleEdge(parent, null, name).To;

    private static IEdge SingleEdge(IVertex parent, string? meta, string? name = null) =>
        Assert.Single(GraphUtil.GetQueryOut(parent, meta, name));

    private sealed class IsolatedStart : IDisposable
    {
        private readonly MinusZero runtime = MinusZero.Instance;
        private readonly string originalPath;
        private readonly IEdge originalStart;
        private readonly DirectoryInfo directory;
        private readonly IEdge start;

        public IsolatedStart()
        {
            originalPath = runtime.ApplicationPath;
            originalStart = SingleEdge(runtime.Root, "Start");
            Assert.False(FileSystemStore.DirectoryVertexDictionary.ContainsKey(ExamplesPath));
            foreach (string name in new[] { ModelFile, DatabaseFile })
            {
                string identifier = $"{ExamplesPath}/{name}";
                Assert.Null(runtime.GetStore(identifier));
                Assert.False(FileSystemStore.FileVertexDictionary.ContainsKey(identifier));
            }

            // DirectoryVertex captures its physical path when constructed.
            directory = Directory.CreateTempSubdirectory("CompiledRetail-");
            originalStart.To.AddExternalReference();
            originalStart.To.Store.RemoveVertexIdentifier(originalStart.To);
            runtime.ApplicationPath = directory.FullName;
            var root = new DirectoryVertex(originalStart.To.Store, FileSystemUtil.StartIdentifierPrefix);
            start = runtime.Root.AddEdge(originalStart.Meta, root);
            runtime.Root.DeleteEdge(originalStart);
        }

        public void CreateEmptyStores()
        {
            // A lookup can open the peer recursively. Keep both files empty so that
            // only ParseExample can populate their graphs, in the requested order.
            string examples = directory.CreateSubdirectory("Examples").FullName;
            File.Create(Path.Combine(examples, ModelFile)).Dispose();
            File.Create(Path.Combine(examples, DatabaseFile)).Dispose();
        }

        public void Dispose()
        {
            try
            {
                foreach (string name in new[] { ModelFile, DatabaseFile })
                {
                    string identifier = $"{ExamplesPath}/{name}";
                    if (runtime.GetStore(identifier) is TextStore store)
                        runtime.RemoveStore(store);
                    if (FileSystemStore.FileVertexDictionary.TryGetValue(identifier, out var file))
                        file.Dispose();
                }
                if (FileSystemStore.DirectoryVertexDictionary.TryGetValue(ExamplesPath, out var folder))
                    folder.Dispose();
            }
            finally
            {
                runtime.Root.DeleteEdge(start);
                start.To.Dispose();
                runtime.ApplicationPath = originalPath;
                originalStart.To.Store.StoreVertexIdentifier(originalStart.To);
                runtime.Root.AddEdge(originalStart.Meta, originalStart.To);
                originalStart.To.RemoveExternalReference();
                directory.Delete(true);
            }
        }
    }
}
