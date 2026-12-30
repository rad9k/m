using m0.FormalTextLanguage;
using m0.Foundation;
using m0.Graph;
using m0.Graph.ExecutionFlow;
using m0.Bootstrap;
using m0.Store;
using m0.Store.FileSystem;
using m0.Store.Json;
using m0.Util;
using m0.ZeroCode;
using m0.ZeroTypes;
using m0.ZeroUML.Instructions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using m0.Lib.REST;



namespace m0
{
    public class MinusZero : IStoreUniverse, IDisposable
    {
        public CancellationTokenSource GracefullExitToken = new CancellationTokenSource();

        bool BuildVariant_m0_COMPOSER = true;

        public string ApplicationPath;

        public CommandLineParameters CommandLineParameters = new CommandLineParameters();

        public IEnumerable<IVertex> BootstrapVertexes;

        public static MinusZero Instance = new MinusZero();

        public bool IsInitialized = false;

        public AccessLevelEnum[] GetStoreDefaultAccessLevelList = new AccessLevelEnum[] { AccessLevelEnum.NoRestrictions };


        public IList<IStore> stores = new List<IStore>(); // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IList<IStore> Stores { get { return stores; } }

        // Full paths of files listed by _bootstrap.m0j. Reopening one of them must not write it back.
        readonly HashSet<string> systemStoreFilePaths =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);


        public IStore tempstore; // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IStore TempStore { get { return tempstore; } }

        IStore emptystore;

        public IStore EmptyStore { get { return emptystore; } }

        public IVertex root; // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IVertex Root { get { return root; } }        

        public IVertex Inherits;

        public IVertex StackFrameInherits;


        public IVertex empty; // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IVertex Empty { get { return empty; } }


        IVertex dolar;

        public IVertex Dolar { get { return dolar; } }


        IUserInteraction _UserInteraction;

        public IUserInteraction UserInteraction { get { return _UserInteraction; } }


        public IFormalTextParser _DefaultFormalTextParser; // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IFormalTextParser DefaultFormalTextParser { get { return _DefaultFormalTextParser; } }


        public IExecuter _DefaultExecuter; // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IExecuter DefaultExecuter { get { return _DefaultExecuter; } }

        //

        public IVertex _DefaultFormalTextLanguage; // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IVertex DefaultFormalTextLanguage { get { return _DefaultFormalTextLanguage; } }


        public IFormalTextGenerator _DefaultFormalTextGenerator; // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IFormalTextGenerator DefaultFormalTextGenerator { get { return _DefaultFormalTextGenerator; } }


        public IVertex tempRoot; // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE

        public IVertex EdgeTarget;
        public IVertex Is;
        public IVertex IsAggregation;

        public bool IsGUIDragging { get; set; }

        //

        private ITransaction transactionStackTop = null;

        public ITransaction GetTopTransaction()
        {
            return transactionStackTop;
        }

        public void SetTopTransaction(ITransaction transaction)
        {
            transactionStackTop = transaction;
        }

        public IVertex CreateTempVertex() //edge
        {
            IEdge edge = TempStore.Root.AddVertexAndReturnEdge(empty, null);

            TempStore.Root.DeleteEdge(edge);

            return edge.To;
        }

        public IEdge CreateTempEdge()
        {
            return CreateTempVertex().AddVertexAndReturnEdge(empty, null);            
        }

        void PreBootstrap()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.CreateSpecificCulture("en-GB");
        }

        void Bootstrap()
        {
            IStore rootstore = new MemoryStore("$-0$ROOT$STORE$", this, new AccessLevelEnum[] { AccessLevelEnum.NoRestrictions });

            root = rootstore.Root;


            Stores.Clear();

            Stores.Add(rootstore);


            tempstore = new MemoryStore("$-0$TEMP$STORE$", this, new AccessLevelEnum[] { AccessLevelEnum.NoRestrictions }, true);

            emptystore = new MemoryStore("$-0$EMPTY$STORE$", this, new AccessLevelEnum[] { AccessLevelEnum.NoRestrictions }, true);

            empty = new IdentifiedVertex("$Empty", emptystore);

            empty.Value = "$Empty";

            emptystore.Root.AddEdge(null, empty);

            tempRoot = TempStore.Root;
        }        

        void Init_AfterZeroCodeDefintionCreated()
        {
            ZeroCode.ZeroCodeEngine zeroCodeEngine = new ZeroCode.ZeroCodeEngine();

            _DefaultFormalTextParser = zeroCodeEngine;
            _DefaultExecuter = zeroCodeEngine;

            _DefaultFormalTextGenerator = zeroCodeEngine;
        }

        void InitRootVariables()
        {
            IVertex System = GraphUtil.GetQueryOutFirst(Root, null, "System");

            IVertex Meta = GraphUtil.GetQueryOutFirst(System, null, "Meta");

            IVertex Base = GraphUtil.GetQueryOutFirst(Meta, null, "Base");
            
            IVertex Vertex = GraphUtil.GetQueryOutFirst(Base, null, "Vertex");

            //

            empty = GraphUtil.GetQueryOutFirst(Base, null, "$Empty"); // there are some bugs related to this and old zeroscript.get ???

            Inherits = GraphUtil.GetQueryOutFirst(Vertex, null, "$Inherits");

            StackFrameInherits = GraphUtil.GetQueryOutFirst(Vertex, null, "$StackFrameInherits");

            dolar = GraphUtil.GetQueryOutFirst(Base, null, "$");

            //            

            IVertex FormalTextLanguage = GraphUtil.GetQueryOutFirst(System, null, "FormalTextLanguage");
            IVertex ZeroCode = GraphUtil.GetQueryOutFirst(FormalTextLanguage, null, "ZeroCode");

            _DefaultFormalTextLanguage = ZeroCode;            

            //

            EdgeTarget = GraphUtil.GetQueryOutFirst(Vertex, null, "$EdgeTarget");

            Is = GraphUtil.GetQueryOutFirst(Vertex, null, "$Is");

            IsAggregation = GraphUtil.GetQueryOutFirst(Vertex, null, "$IsAggregation");
        }        
   

        void AddDrives()
        {
            IVertex localComputer = root.Get(false, @"Hardware\LocalComputer:");

            DriveInfo[] drives = DriveInfo.GetDrives();

            IVertex DriveMeta = Root.Get(false, @"System\Meta\Store\FileSystem\Drive");

            IVertex ComputerDrive = Root.Get(false, @"System\Meta\Hardware\Computer\Drive");

            string fileSystemStoreTypeName =
                typeof(FileSystemStore).AssemblyQualifiedName;

            StringComparer driveIdentifierComparer =
                OperatingSystem.IsWindows()
                    ? StringComparer.OrdinalIgnoreCase
                    : StringComparer.Ordinal;

            foreach (DriveInfo driveInfo in drives)
            {
                string driveName = driveInfo.Name;

                DriveType driveType = driveInfo.DriveType;

                if (driveType != DriveType.Fixed
                    && driveType != DriveType.Removable
                    && driveType != DriveType.Network)
                    continue;

                string driveIdentifier =
                    FileSystemUtil.NormalizeFileSystemIdentifier(driveName);

                FileSystemStore fileSystemStore =
                    (FileSystemStore)Stores.FirstOrDefault(store =>
                        store.TypeName == fileSystemStoreTypeName &&
                        driveIdentifierComparer.Equals(
                            store.Identifier,
                            driveIdentifier));

                if (fileSystemStore == null)
                    fileSystemStore =
                        (FileSystemStore)GetStore(
                            fileSystemStoreTypeName,
                            driveIdentifier);

                //fileSystemStore.IncludeFileContent = true;

                Root.AddEdge(DriveMeta, fileSystemStore.Root);

                localComputer.AddEdge(ComputerDrive, fileSystemStore.Root);
            }
        }

        public MinusZero()
        {
            
        }

        private System.IO.StreamWriter logFile;

        public bool DoLog = true;

        public bool DeferAutostart;

        public bool DeferBinaryBootstrapImports;

        public int LogLevel;

        public void InitializeLog()   // need this public hack for LegacySystem_m0 based generation in m0_SYSTEM_GENERATE
        {
            if (DoLog)
            {
                logFile = new System.IO.StreamWriter("log.txt");
                logFile.AutoFlush = true;
            }
        }

        public void Log(int Level, string Where, string What)
        {
            Log(Level, 0, Where, What);
        }

        public void Log(int Level, int nesting, string Where, string What)
        {
            StringBuilder pre = new StringBuilder();

            for (int x = 0; x < nesting; x++)
                pre.Append(" . ");

            if (DoLog && Level <= LogLevel)
                logFile.WriteLine(System.DateTime.Now.ToLongTimeString() + ":" + System.DateTime.Now.Millisecond + "[" + Level + "]:" + " " + pre + Where + ": " + What);
        }

        private void DisposeLog()
        {

        Log(0, "DisposeLog", "STOP");
            logFile.Close();
        }

        ///
        
        bool disposed = false;

        public void Dispose()
        {
            if (!disposed)
            {
                Finalize();

                DisposeLog();

                disposed = true;
            }
        }

        public void Fatal()
        {
            Finalize();
        }

        void Finalize()
        {
            UserInteraction.UserInteractionFinalize();
            

            GraphChangeTriggerWatcher.RemoveAllGraphChangeTriggers();

            ExecutionFlowHelper.CommitTransaction();

            CommitTransaction();

            Environment.Exit(-1);
        }

        

        public void Refresh()
        {
            List<StoreId> StoresPersistency = new List<StoreId>();

            foreach (IStore s in Stores)
            {
                StoreId e = new StoreId(s.TypeName, s.Identifier);

                StoresPersistency.Add(e);

                s.Close();
            }

            Bootstrap();

            foreach (StoreId e in StoresPersistency)
            {
                GetStore(e.TypeName, e.Identifier);
            }

        }

        public void StartTransaction()
        {
            foreach (ITransactionRoot r in Stores)
                r.StartTransaction();
        }

        public void RollbackTransaction()
        {
            foreach (IStore s in Stores)
                s.Detach();

            foreach (IStore s in Stores)
                s.RollbackTransaction();

            foreach (IStore s in Stores)
                s.Attach();
        }

        public void CommitTransaction()
        {
            foreach (IStore s in Stores)
                if (s is ICommitBeforeGlobalDetachStore)
                    s.CommitTransaction();

            foreach (IStore s in Stores)
                s.Detach();

            foreach (IStore s in Stores)
                if (!(s is ICommitBeforeGlobalDetachStore))
                    s.CommitTransaction();

            foreach (IStore s in Stores)
                s.Attach();
        }

        public IStore GetStore(string StoreTypeName, string StoreIdentifier)
        {
            IStore store = Stores.Where(s => s.TypeName == StoreTypeName & s.Identifier == StoreIdentifier).FirstOrDefault();

            if (store != null)
                return store;

            store = (IStore)Activator.CreateInstance(Type.GetType(StoreTypeName), new object[] { StoreIdentifier, this, GetStoreDefaultAccessLevelList });

            //Stores.Add(store);
            // store's constructor does this

            return store;
        }

        public IStore GetStore(string StoreIdentifier)
        {
            IStore store = Stores.Where(s => s.Identifier == StoreIdentifier).FirstOrDefault();

            if (store != null)
                return store;

            return null;
        }

        public void RemoveStore(IStore store)
        {
            Stores.Remove(store);
        }

        public void ClearSystemStoreFiles()
        {
            systemStoreFilePaths.Clear();
        }

        public void RegisterSystemStoreFile(string storeFilePath)
        {
            string fullPath = NormalizeSystemStoreFilePath(storeFilePath);

            if (fullPath != null)
                systemStoreFilePaths.Add(fullPath);
        }

        public bool IsSystemStoreFile(string storeFilePath)
        {
            string fullPath = NormalizeSystemStoreFilePath(storeFilePath);

            return fullPath != null && systemStoreFilePaths.Contains(fullPath);
        }

        string NormalizeSystemStoreFilePath(string storeFilePath)
        {
            if (string.IsNullOrWhiteSpace(storeFilePath))
                return null;

            try
            {
                return FileSystemUtil.GetPhysicalFileName(
                    storeFilePath);
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (NotSupportedException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
        }

        void FillBootstrapVertexes()
        {
            BootstrapVertexes = GraphUtil.GetSubGraphWithoutLinksAsList(root);
        }

        void AddHardware()
        {
            IVertex Hardware = root.AddVertex(null, "Hardware");

            IVertex localComputer = VertexOperations.AddInstance(Hardware, root.Get(false, @"System\Meta\Hardware\Computer"));

            localComputer.Value = "my";

            Hardware.AddEdge(root.Get(false, @"System\Meta\Hardware\LocalComputer"), localComputer);
        }

        public void StaticMetaInitialize()
        {
            GraphChangeTrigger.Initialize();
            ExecutionFlowHelper.Initialize();
            GraphChangeTransactionAtom.Initialize();
            Transaction.Initialize();            
        }

        void CreateAutostart()
        {
            if (CommandLineParameters != null && CommandLineParameters.NoAutostart)
                return;

            string autostartDirectory = "autostart";

            if (CommandLineParameters != null && !string.IsNullOrWhiteSpace(CommandLineParameters.Autostart))
                autostartDirectory = CommandLineParameters.Autostart;

            FileSystemUtil.CreateDirectoryIfNotExist(ApplicationPath, autostartDirectory);

            string autostartPath = Path.Combine(ApplicationPath, autostartDirectory);

            FileSystemLoader fsl = new FileSystemLoader(autostartPath);

            IVertex autostartVertex = root.AddVertex(null, "Autostart");

            fsl.Load(autostartVertex);        
        }

        void CreateStart()
        {
            FileSystemStore startStore =
                (FileSystemStore)FileSystemUtil.GetFileStore(
                    this,
                    typeof(FileSystemStore).AssemblyQualifiedName,
                    FileSystemUtil.StartIdentifierPrefix);

            if (startStore?.Root != null)
                root.AddEdge(
                    root.Get(
                        false,
                        @"System\Meta\Store\FileSystem\Start"),
                    startStore.Root);
        }

        void CreateTempAndWorkAndServer()
        {                                   
            root.AddVertex(null, "Temp");
            root.AddVertex(null, "Work");
            root.AddVertex(null, "Server");
        }

        void Autostart()
        {
            if (CommandLineParameters != null && CommandLineParameters.NoAutostart)
                return;

            IVertex autostartVertex = root.Get(false, "Autostart");

            if (autostartVertex == null)
                return;

            IExecution exe = new ZeroCodeExecution(autostartVertex);

            foreach (IEdge e in autostartVertex)
                e.To.Execute(exe);
        }

        public void SetUserInteraction(IUserInteraction userInteraction)
        {
            _UserInteraction = userInteraction;
        }

        public void Initialize()
        {
            if (IsInitialized)
                return;

            LogLevel = CommandLineParameters.GetM0LogLevel();

            ApplicationPath = AppContext.BaseDirectory;
                //Path.GetDirectoryName(typeof(MinusZero).Assembly.Location);

            InitializeGracefullExit();

            InitializeLog();

            PreBootstrap();

            Bootstrap();

            IVertex bootstrapEmpty = empty;

            ExecutionFlowHelper.StartTransaction();

            ExecutionFlowHelper.GraphChangeWatchOff();

            try
            {
                LoadFromBootstrap.Execute();
            }
            finally
            {
                ExecutionFlowHelper.GraphChangeWatchOn();
            }

            InitRootVariables();

            foreach (IEdge rootEdge in root.OutEdgesRaw.ToList())
                if (ReferenceEquals(rootEdge.Meta, bootstrapEmpty))
                {
                    IVertex toVertex = rootEdge.To;
                    root.DeleteEdge(rootEdge);
                    root.AddEdge(empty, toVertex);
                }

            emptystore.Root.DeleteEdge(emptystore.Root.OutEdgesRaw[0]);

            MinusZero.Instance.Log(1, "MinusZero.Initialize",
                "Empty is Base $Empty store=" + (empty != null && empty.Store != null ? empty.Store.Identifier : "null"));

            Init_AfterZeroCodeDefintionCreated();

            FillBootstrapVertexes();

            AddHardware();

            UserInteraction.UserInteractionInitialize();

            StaticMetaInitialize();

            m0.Graph.ExecutionFlow.Initialize.Run();

            AddDrives();

            CommandLineParameters.CommandLineExecute_BeforeInitialisation();

            CreateStart();

            CreateTempAndWorkAndServer();

            BuildVariantsInitialize();

            if (!DeferAutostart)
                CreateAutostart();

            CommandLineParameters.CommandLineExecute_AfterInitialisation();

            ExecutionFlowHelper.CommitTransaction();

            IsInitialized = true;

            ExecutionFlowHelper.StartAmbientTransaction();
        }

        private void InitializeGracefullExit()
        {
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                GracefullExitToken.Cancel();        
            };

            AppDomain.CurrentDomain.ProcessExit += (s, e) =>
            {                
                GracefullExitToken.Cancel();        
                //Thread.Sleep(5000);  
            };

        }

        public void BuildVariantsInitialize()
        {
            if (BuildVariant_m0_COMPOSER)
                BuildVariants.m0_COMPOSER.RuntimeInitialize();
        }

        public void RunDeferredStartup()
        {
            if (DeferAutostart)
            {
                ExecutionFlowHelper.StartTransaction();

                CreateAutostart();

                ExecutionFlowHelper.CommitTransaction();
            }

            Initialize_AfterPossibleUXInitialized();
        }

        public void Initialize_AfterPossibleUXInitialized()
        {
            ExecutionFlowHelper.StartTransaction();

            Autostart();

            ExecutionFlowHelper.CommitTransaction();
        }
    }
}