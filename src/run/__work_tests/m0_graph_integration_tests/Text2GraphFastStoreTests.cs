using System.Runtime.CompilerServices;
using m0;
using m0.Foundation;
using m0.Graph;
using m0.Store.FileSystem;
using m0.Store.Text;
using m0.ZeroCode.Helpers;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Text2GraphFastStoreTests
{
    public Text2GraphFastStoreTests(BootstrapFixture fixture)
    {
        _ = fixture;
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void OnlineRetailLinksResolveInEitherOrder(bool databaseFirst, bool supplyStructure)
    {
        using var schema = new StructureSchema(supplyStructure);
        using var files = new IsolatedStart();
        const string modelFile = "OnlineRetail.m0t";
        const string databaseFile = "OnlineRetailDB.m0t";
        files.CopyExample(modelFile);
        files.CopyExample(databaseFile);

        var (modelRoot, databaseRoot) = files.LoadPair(modelFile, databaseFile, databaseFirst);
        IVertex system = Child(modelRoot, "OnlineRetail");
        IVertex model = Child(system, "OnlineRetailModel");
        IVertex backend = Child(system, "BackendService");
        IVertex maintenance = Child(backend, "Maintenance");
        IVertex frontend = Child(backend, "FrontendService");
        IEdge databaseEdge = SingleEdge(databaseRoot, null, "OnlineRetailDB");
        IVertex database = databaseEdge.To;
        IEdge shop = SingleEdge(database, null, "MyShop");
        Assert.Same(Child(model, "Shop"), shop.Meta);
        Assert.Same(shop.Meta, SingleEdge(shop.To, "$Is").To);
        AssertCatalog(model, shop.To);
        Assert.Same(Child(model, "PaymentMethod"), SingleEdge(Child(model, "CardPaymentMethod"), "$Inherits").To);
        Assert.Same(Child(model, "PaymentMethod"), SingleEdge(Child(model, "PayPalPaymentMethod"), "$Inherits").To);
        Assert.Same(model, SingleEdge(database, schema.Available ? "Model" : null, "OnlineRetailModel").To);
        Assert.Same(database, SingleEdge(backend, schema.Available ? "ReadWrite" : null, "OnlineRetailDB").To);
        if (schema.Available)
        {
            Assert.Same(schema.Database, databaseEdge.Meta);
            var states = SingleEdge(model, "Automata", "OrderState").To;
            var initial = SingleEdge(states, "State", "CompletingOrder").To;
            Assert.Same(Child(states, "PaymentStarted"), SingleEdge(initial, "Transition").To);
        }
        Assert.Same(frontend, SingleEdge(maintenance, "$ImportDirectMeta", "FrontendService").To);
        foreach (IVertex package in new[] { maintenance, frontend })
        {
            Assert.Same(model, SingleEdge(package, "$ImportDirectMeta", "OnlineRetailModel").To);
            Assert.Same(database, SingleEdge(package, "$ImportDirectMeta", "OnlineRetailDB").To);
        }

        Assert.Contains(shop.To.InEdgesRaw, edge => ReferenceEquals(edge.From.Store, modelRoot.Store));
        IVertex view = Child(system, "OnlineRetail");
        IVertex baseEdge = SingleEdge(view, "BaseEdge").To;
        Assert.Same(modelRoot, SingleEdge(baseEdge, "From").To);
        Assert.Same(system, SingleEdge(baseEdge, "To").To);
        IVertex databaseView = Assert.Single(GraphUtil.GetQueryOut(view, "Item", null)
            .Select(item => SingleEdge(item.To, "BaseEdge").To),
            vertex => ReferenceEquals(SingleEdge(vertex, "From").To, databaseRoot));
        Assert.Same(databaseEdge.Meta, SingleEdge(databaseView, "Meta").To);
        Assert.Same(database, SingleEdge(databaseView, "To").To);
        AssertNoPlaceholders(databaseRoot, allowEmpty: !schema.Available);
        // The model deliberately uses @$Empty in its diagrams and transitions.
        AssertNoPlaceholders(modelRoot, allowEmpty: true);
    }

    // The docker bootstrap lacks the desktop Structure package. Exercise the
    // unmodified bootstrap as well as a small in-memory schema for these metas.
    private sealed class StructureSchema : IDisposable
    {
        private readonly IEdge? added;
        private readonly IEdge? binding;
        private readonly IEdge? quickBinding;
        private readonly IEdge? direct;
        internal IVertex? Database { get; }
        internal bool Available => Database != null;

        internal StructureSchema(bool supply)
        {
            var runtime = MinusZero.Instance;
            var meta = runtime.Root.Get(false, @"System\Meta");
            var structure = GraphUtil.GetQueryOutFirst(meta, null, "Structure");
            if (structure == null && supply)
            {
                added = runtime.TempStore.Root.AddVertexAndReturnEdge(runtime.Empty, "Structure");
                structure = added.To;
                structure.AddVertex(runtime.Empty, "System").AddVertex(runtime.Empty, "Component");
                structure.AddVertex(runtime.Empty, "Model");
                structure.AddVertex(runtime.Empty, "Component").AddVertex(runtime.Empty, "ReadWrite");
                structure.AddVertex(runtime.Empty, "Database").AddVertex(runtime.Empty, "Model");
                var dictionaries = DictionariesForText2GraphProcessingFast.Get(runtime.DefaultFormalTextLanguage);
                binding = dictionaries.importMetaList.AddEdge(structure, structure);
                var quick = runtime.TempStore.Root.AddVertex(runtime.Empty, "Quick");
                quick.AddEdge(runtime.Empty, structure);
                quickBinding = dictionaries.importMetaList.AddEdge(quick, quick);
                var types = structure.AddVertex(runtime.Empty, "TestTypes");
                types.AddVertex(runtime.Empty, "Automata").AddVertex(runtime.Empty, "State")
                    .AddVertex(runtime.Empty, "Transition");
                direct = dictionaries.importDirectMetaList.AddEdge(runtime.Empty, types);
            }
            if (structure != null) Database = Child(structure, "Database");
        }

        public void Dispose()
        {
            if (direct != null) direct.From.DeleteEdge(direct);
            if (quickBinding != null) quickBinding.From.DeleteEdge(quickBinding);
            if (binding != null) binding.From.DeleteEdge(binding);
            if (added != null) added.From.DeleteEdge(added);
        }
    }

    private static void AssertCatalog(IVertex model, IVertex shop)
    {
        IVertex categoryType = Child(model, "Category");
        IVertex productType = Child(model, "Product");
        IList<IEdge> categories = GraphUtil.GetQueryOut(shop, "Category", null);
        Assert.Equal(3, categories.Count);
        int productCount = 0;
        foreach (IEdge category in categories)
        {
            Assert.Same(categoryType, category.Meta);
            Assert.Same(categoryType, SingleEdge(category.To, "$Is").To);
            IList<IEdge> products = GraphUtil.GetQueryOut(category.To, "Product", null);
            Assert.NotEmpty(products);
            productCount += products.Count;
            foreach (IEdge product in products)
            {
                Assert.Same(productType, product.Meta);
                Assert.Same(productType, SingleEdge(product.To, "$Is").To);
                Assert.Same(Child(productType, "Name"), SingleEdge(product.To, "Name").Meta);
            }
        }
        Assert.Equal(25, productCount);

        IVertex user = SingleEdge(shop, "User").To;
        Assert.Same(Child(model, "User"), SingleEdge(user, "$Is").To);
        var card = GraphUtil.GetQueryOut(user, "PaymentMethod", null)[0].To;
        var brand = Child(model, "CardBrand");
        Assert.Same(Child(brand, "Visa"), SingleEdge(card, "Brand").To);
        Assert.NotSame(Child(brand, "Visa"), Child(brand, "Mastercard"));
        IVertex order = SingleEdge(user, "Order").To;
        var state = SingleEdge(order, "State");
        Assert.Same(Child(Child(model, "Order"), "State"), state.Meta);
        Assert.Same(Child(Child(model, "OrderState"), "PaymentCompleted"), state.To);
        Assert.Same(SingleEdge(user, "Address").To, SingleEdge(order, "Address").To);
        IList<IEdge> orderedProducts = GraphUtil.GetQueryOut(order, "Product", null);
        Assert.Equal(2, orderedProducts.Count);
        Assert.Same(GraphUtil.GetQueryOut(categories[0].To, "Product", null)[2].To, orderedProducts[0].To);
        Assert.Same(GraphUtil.GetQueryOut(categories[2].To, "Product", null)[1].To, orderedProducts[1].To);
    }

    private static void AssertNoPlaceholders(IVertex root, bool allowEmpty)
    {
        var seen = new HashSet<IVertex>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<IVertex>();
        pending.Push(root);
        while (pending.TryPop(out IVertex? vertex))
        {
            if (!seen.Add(vertex))
                continue;
            foreach (IEdge edge in vertex.OutEdgesRaw)
            {
                Assert.IsNotType<ToVertexMock>(edge.Meta);
                Assert.IsNotType<ToVertexMock>(edge.To);
                if (!allowEmpty)
                    Assert.True(edge.Meta != null && edge.Meta != MinusZero.Instance.Empty && edge.To != MinusZero.Instance.Empty,
                        $"Unresolved database edge: {Describe(edge)}");
                if (ReferenceEquals(edge.To.Store, root.Store))
                    pending.Push(edge.To);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MutualLinksResolveBothEndpointsDespiteDuplicateNames(bool rightFirst)
    {
        using var files = new IsolatedStart();
        files.Write("Left", MutualSource("Right"));
        files.Write("Right", MutualSource("Left"));
        var (left, right) = files.LoadPair("Left.m0t", "Right.m0t", rightFirst);
        AssertPeer(left, right);
        AssertPeer(right, left);
    }

    private static string MutualSource(string peer)
    {
        string peerRoot = $@"@Start:\Examples\'{peer}.m0t'\$Store:";
        return "\t\"Kind\"\n\t\"Target\"\n\t\"Source\"\n" +
            $"\t\t<{peerRoot}\\Kind :: {peerRoot}\\Target>";
    }

    private static void AssertPeer(IVertex source, IVertex peer)
    {
        IEdge link = Assert.Single(Child(source, "Source").OutEdgesRaw);
        Assert.True(link.Meta != MinusZero.Instance.Empty && link.To != MinusZero.Instance.Empty,
            $"Unresolved link in {source.Store.Identifier}: {Describe(link)}");
        Assert.Same(Child(peer, "Kind"), link.Meta);
        Assert.Same(Child(peer, "Target"), link.To);
    }

    [Fact]
    public void QualifiedSelfAndExternalLinksKeepSameNamedTargetsDistinct()
    {
        using var files = new IsolatedStart();
        files.Write("Peer", "\t\"Kind\"\n\t\"Target\"");
        files.Write("Local", MutualSource("Peer") +
            "\n\t\"Self\"\n\t\t<@Start:\\Examples\\'Local.m0t'\\$Store:\\Kind :: " +
            "@Start:\\Examples\\'Local.m0t'\\$Store:\\Target>");
        var (local, peer) = files.LoadPair("Local.m0t", "Peer.m0t", rightFirst: false);
        AssertPeer(local, peer);
        IEdge self = Assert.Single(Child(local, "Self").OutEdgesRaw);
        Assert.Same(Child(local, "Kind"), self.Meta);
        Assert.Same(Child(local, "Target"), self.To);
        Assert.NotSame(Child(peer, "Kind"), self.Meta);
        Assert.NotSame(Child(peer, "Target"), self.To);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DeferredRootEdgesRetainOrderAndMultiplicityAcrossTwoLateStores(bool metaFirst)
    {
        using var files = new IsolatedStart();
        const string link = @"<@Start:\Examples\'Schema.m0t'\$Store:\Field :: @Start:\Examples\'Values.m0t'\$Store:\Value>";
        files.Write("Root", $"\t\"Before\"\n\t{link}\n\t\"Between\"\n\t{link}\n\t\"After\"");
        IVertex owner = files.Load("Root.m0t");
        Assert.Equal(5, owner.OutEdgesRaw.Count);
        files.Write("Schema", "\t\"Field\"");
        files.Write("Values", "\t\"Value\"");
        var (schema, values) = files.LoadPair("Schema.m0t", "Values.m0t", !metaFirst);
        var edges = owner.OutEdgesRaw;
        Assert.Equal(5, edges.Count);
        Assert.Equal("Before", edges[0].To.Value);
        Assert.Equal("Between", edges[2].To.Value);
        Assert.Equal("After", edges[4].To.Value);
        Assert.NotSame(edges[1], edges[3]);
        foreach (var index in new[] { 1, 3 })
        {
            Assert.Same(Child(schema, "Field"), edges[index].Meta);
            Assert.Same(Child(values, "Value"), edges[index].To);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingPeerResolvesWhenItsStoreLoads(bool refreshDirectory)
    {
        using var files = new IsolatedStart();
        files.Write("Early", MutualSource("Late"));
        IVertex early = files.Load("Early.m0t");
        IVertex source = Child(early, "Source");
        Assert.Empty(GraphUtil.GetQueryOut(source, "Kind", null));
        Assert.Empty(GraphUtil.GetQueryOut(source, null, "Target"));
        files.Write("Late", "\t\"Kind\"\n\t\"Target\"");
        if (refreshDirectory)
            Assert.IsType<DirectoryVertex>(FileSystemUtil.GetFileSystemVertex("Start:/Examples")).Refresh();
        IVertex late = files.Load("Late.m0t");
        AssertPeer(early, late);
    }

    private static IVertex Child(IVertex parent, string name) =>
        SingleEdge(parent, null, name).To;

    private static string Describe(IEdge edge) =>
        $"{GraphUtil.GetStringValueOrNull(edge.Meta)} -> {GraphUtil.GetStringValueOrNull(edge.To)}";

    private static IEdge SingleEdge(IVertex parent, string? meta, string? name = null)
    {
        IList<IEdge> edges = GraphUtil.GetQueryOut(parent, meta, name);
        Assert.True(edges.Count == 1,
            $"{parent.Store.Identifier}/{GraphUtil.GetStringValueOrNull(parent)} expected one {meta}:{name}, " +
            $"got {edges.Count}. Edges: {string.Join(", ", parent.OutEdgesRaw.Select(Describe))}");
        return edges[0];
    }

    private sealed class IsolatedStart : IDisposable
    {
        private readonly string originalPath = MinusZero.Instance.ApplicationPath;
        private readonly IEdge originalStart = SingleEdge(MinusZero.Instance.Root, "Start");
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("Text2Graph-");
        private readonly IEdge start;
        private readonly string examples;

        public IsolatedStart()
        {
            MinusZero runtime = MinusZero.Instance;
            const string prefix = "Start:/Examples/";
            Assert.DoesNotContain(runtime.Stores, store => store is TextStore &&
                store.Identifier.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            Assert.False(FileSystemStore.DirectoryVertexDictionary.ContainsKey("Start:/Examples"));
            Assert.DoesNotContain(FileSystemStore.FileVertexDictionary.Keys,
                id => id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            examples = directory.CreateSubdirectory("Examples").FullName;
            // DirectoryVertex captures a physical DirectoryInfo at construction.
            // Rebind Start as well as ApplicationPath so the two lookup routes agree.
            originalStart.To.AddExternalReference();
            originalStart.To.Store.RemoveVertexIdentifier(originalStart.To);
            runtime.ApplicationPath = directory.FullName;
            var root = new DirectoryVertex(originalStart.To.Store, FileSystemUtil.StartIdentifierPrefix);
            start = runtime.Root.AddEdge(originalStart.Meta, root);
            runtime.Root.DeleteEdge(originalStart);
        }

        public void CopyExample(string name, [CallerFilePath] string testPath = "")
        {
            string source = Path.Combine(Path.GetDirectoryName(testPath)!, "..", "..",
                "m0_desktop", "_bin", "Examples", name);
            File.Copy(source, Path.Combine(examples, name));
        }

        public void Write(string name, string body)
        {
            File.WriteAllText(Path.Combine(examples, name + ".m0t"),
                "System\\FormalTextLanguage\\ZeroCode_VertexAndManyLines\n\"\"\n" + body);
        }

        public (IVertex, IVertex) LoadPair(string left, string right, bool rightFirst)
        {
            IVertex first = LoadRoot(rightFirst ? right : left);
            IVertex second = LoadRoot(rightFirst ? left : right);
            AssertParsed(first);
            AssertParsed(second);
            return rightFirst ? (second, first) : (first, second);
        }

        public IVertex Load(string name)
        {
            IVertex root = LoadRoot(name);
            AssertParsed(root);
            return root;
        }

        private IVertex LoadRoot(string name)
        {
            string path = Path.Combine(examples, name);
            IVertex file = FileSystemUtil.GetFileSystemVertex(path);
            Assert.NotNull(file);
            IVertex root = SingleEdge(file, "$Store").To;
            Assert.IsType<TextStore>(root.Store);
            Assert.Equal("Start:/Examples/" + name, root.Store.Identifier);
            Assert.Same(root.Store.Root, root);
            return root;
        }

        private static void AssertParsed(IVertex root)
        {
            IVertex? errors = GraphUtil.GetQueryOutFirst(root, "$ParseArtefacts", null);
            if (errors != null)
                Assert.Fail($"{root.Store.Identifier} parse errors: " + string.Join("; ", errors.OutEdgesRaw
                    .Select(error => string.Join(", ", error.To.OutEdgesRaw.Select(Describe)))));
        }

        public void Dispose()
        {
            MinusZero runtime = MinusZero.Instance;
            foreach (string file in Directory.GetFiles(examples))
            {
                string id = FileSystemUtil.GetCanonicalFileIdentifier(file);
                if (runtime.GetStore(id) is TextStore store)
                    runtime.RemoveStore(store);
                if (FileSystemStore.FileVertexDictionary.TryGetValue(id, out IVertex? vertex))
                    vertex.Dispose();
            }
            if (FileSystemStore.DirectoryVertexDictionary.TryGetValue("Start:/Examples", out IVertex? folder))
                folder.Dispose();
            // Dispose while these identifiers still belong to this sandbox.
            // Otherwise the next transaction tries to unregister the restored Start.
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
