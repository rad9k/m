using m0.FormalTextLanguage;
using m0.Foundation;
using m0.Graph;
using m0.Graph.ExecutionFlow;
using m0.LegacySystem;
using m0.LegacySystem.Graph;
using m0.Store;
using m0.Store.FileSystem;
using m0.Util;
using m0.ZeroTypes;
using m0.ZeroTypes.UX;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Claims;
using System.Threading;
using System.Xml.Linq;
using static m0_SYSTEM_GENERATE.Util.GenerateUtil;

namespace m0
{

    public class LegacySystem_MinusZero : IStoreUniverse, IDisposable
    {
        IVertex HasBaseEdge_BaseEdge_section;

        //

        public static LegacySystem_MinusZero Instance = new LegacySystem_MinusZero();

        public bool IsInitialized = false;

        public AccessLevelEnum[] GetStoreDefaultAccessLevelList = new AccessLevelEnum[] { AccessLevelEnum.NoRestrictions };


        IList<IStore> stores = new List<IStore>();

        public IList<IStore> Stores { get { return stores; } }


        IStore tempstore;

        public IStore TempStore { get { return tempstore; } }

        IStore emptystore;

        public IStore EmptyStore { get { return emptystore; } }


        IVertex root;

        public IVertex Root { get { return root; } }

        public IVertex Inherits;

        public IVertex StackFrameInherits;

        IVertex empty;

        public IVertex Empty { get { return empty; } }

        IVertex dolar;

        public IVertex Dolar { get { return dolar; } }

        IUserInteraction _DefaultUserInteraction;

        public IUserInteraction DefaultUserInteraction { get { return _DefaultUserInteraction; } }


        //

        IFormalTextParser _DefaultParser;

        public IFormalTextParser DefaultParser { get { return _DefaultParser; } }


        IExecuter _DefaultExecuter;

        public IExecuter DefaultExecuter { get { return _DefaultExecuter; } }

        //

        private IVertex _DefaultFormalTextLanguage;

        public IVertex DefaultFormalTextLanguage { get { return _DefaultFormalTextLanguage; } }



        IFormalTextGenerator _DefaultCodeGenerator;

        public IFormalTextGenerator DefaultCodeGenerator { get { return _DefaultCodeGenerator; } }


        public IVertex EdgeTarget;
        public IVertex Is;
        public IVertex IsAggregation;

        public bool IsGUIDragging { get; set; }

        //

        public IVertex CreateTempVertex()
        {
            return new m0.Graph.EasyVertex(this.tempstore);
        }

        public IVertex tempRoot;

        public IEdge CreateTempEdge()
        {
            return new EasyEdge(tempRoot, empty, CreateTempVertex());
        }

        void PreBootstrap()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.CreateSpecificCulture("en-GB");
        }

        void Bootstrap()
        {
            MinusZero.Instance.stores = stores;

            IStore rootstore = new MemoryStore("$-0$ROOT$STORE$", this, new AccessLevelEnum[] { AccessLevelEnum.NoRestrictions });

            root = rootstore.Root;

            MinusZero.Instance.root = root;

            Stores.Clear();

            Stores.Add(rootstore);


            tempstore = new MemoryStore("$-0$TEMP$STORE$", this, new AccessLevelEnum[] { AccessLevelEnum.NoRestrictions }, true);

            MinusZero.Instance.tempstore = tempstore;

            // Create $Empty in the root store so generated graphs do not depend on $-0$EMPTY$STORE$.
            empty = new m0.Graph.EasyVertex(rootstore);

            empty.Value = "$Empty";

            empty.AddExternalReference();

            MinusZero.Instance.empty = empty;

            MinusZero.Instance.Log(0, "LegacySystem.Bootstrap",
                "Created $Empty in root store=" + empty.Store.Identifier);


            tempRoot = CreateTempVertex();

            MinusZero.Instance.tempRoot = tempRoot;

        }

        void Init()
        {
            _DefaultUserInteraction = null;
        }

        public void Init_AfterZeroCodeDefintionCreated()
        {
            ZeroCode.ZeroCodeEngine zeroCodeEngine = new ZeroCode.ZeroCodeEngine();

            _DefaultParser = zeroCodeEngine;
            _DefaultExecuter = zeroCodeEngine;
            _DefaultCodeGenerator = zeroCodeEngine;

            MinusZero.Instance._DefaultFormalTextParser = DefaultParser;
            MinusZero.Instance._DefaultExecuter = DefaultExecuter;
            MinusZero.Instance._DefaultFormalTextGenerator = DefaultCodeGenerator;
        }


        void CreateSystem()
        {
            IVertex system = Root.AddVertex(null, "System");

            // turned off for now
            // system.AddVertex(null,"Session").AddVertex(null,"Visualisers");

            IVertex meta = system.AddVertex(null, "Meta");

            IVertex tl = system.AddVertex(null, "FormalTextLanguage");

            IVertex sto = meta.AddVertex(null, "Store");
        }

        void CreatePresentation()
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(sm, sm, "{Presentation{$Hide,$DisplayLarger,$UpdateAfterInteractionEnd}}");
        }

        void CreateSystemMetaBase_Part1()
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            IVertex baseVertex = sm.AddVertex(null, "Base");

            MinusZero.Instance.Log(0, "CreateSystemMetaBase_Part1", "Created Base");

            baseVertex.AddEdge(null, Empty);

            Empty.RemoveExternalReference();

            MinusZero.Instance.Log(0, "CreateSystemMetaBase_Part1",
                "Attached $Empty to Base, Empty store=" + Empty.Store.Identifier);

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(baseVertex, null, "{$,Vertex{$IsLink,$ForceLinkInEdgeTargetInEdge,$Inherits,$NoInherit,$NoCopy,$DndAlwaysCopy,$StackFrameInherits,$Is,$EdgeTarget,$VertexTarget,$AddIsAggregationInInstance,$IsAggregation,$MinCardinality,$MaxCardinality,$MaxTargetCardinality,$DefaultValue,$DefaultValueLink,$DefaultViewVisualiser,$DefaultEditVisualiser,$DefaultOpenVisualiser,$Group,$Section,$Description,$Name,$BusinessId,$BusinessIdShortName,$ExecutableEndPoint,$GraphChangeTrigger,$VertexEval,$InstanceCreationPriority,$EmptyValueInstance,$EmptyMetaInstance,MetaEdge,Author,Dependency,$TargetQuery,UserCommand,HelpURL},$Import,$ImportMeta,$Keyword,$KeywordGroupDefinition,$$KeywordGroup,$$KeywordManyRoot,$$LocalRoot,$$StartInLocalRoot,$$EmptyKeyword,$$NewVertexKeyword,$$ForceNewVertex,$$LinkKeyword,$$NonSelfRecursiveParameters,$$Import,$$ImportDirect,$$ImportMeta,$$ImportDirectMeta,$$NoSequentialExecution,$$NextAtomRoot,$NewLine,$ParseRoot,$ParseArtefacts,$ForceMetaInLink,Link,Contains,Home}");

            MinusZero.Instance.Log(0, "CreateSystemMetaBase_Part1", "Parsed Base contents");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Link").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$IsLink"),
                null);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Contains").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$IsAggregation"),
                null);


            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Presentation\$Hide").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Presentation\$Hide").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), Empty);

            RootVariableVertexLinksCreate();


            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$Is").AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"Presentation\$Hide"), "0");



            //

            // sm.Get(false, @"Base\Vertex\$EdgeTarget").AddEdge(sm.Get(false, @"*$EdgeTarget"), sm.Get(false, @"Base\Vertex")); // TO BE DONE. now there is very strange error in query mechanics

            // sm.Get(false, @"Base\Vertex\$EdgeTarget").AddEdge(sm.Get(false, @"Base\Vertex\$EdgeTarget"), _vertex_); // not working too...

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$VertexTarget").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex"));

            // sm.Get(false, @"Base\Vertex\$VertexTarget").AddEdge(sm.Get(false, @"*$EdgeTarget"), _vertex_);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$Inherits").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$Inherits").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$MinCardinality"),
                "0");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$Inherits").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$MaxCardinality"),
                "-1");            

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$Inherits").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$NoInherit"),
                Empty);
          
            //

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$Is").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex"));


            //sm.Get(false, @"Base\Vertex\$DefaultViewVisualiser").AddEdge(sm.Get(false, @"*$EdgeTarget"), sm.Get(false, @"Base\Vertex"));

            //sm.Get(false, @"Base\Vertex\$DefaultEditVisualiser").AddEdge(sm.Get(false, @"*$EdgeTarget"), sm.Get(false, @"Base\Vertex"));

            // sm.Get(false, @"Base\Vertex\$DefaultOpenVisualiser").AddEdge(sm.Get(false, @"*$EdgeTarget"), sm.Get(false, @"Base\Vertex"));  

            // hack for now

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$DefaultViewVisualiser").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsLink"),
                Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$DefaultEditVisualiser").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsLink"),
                Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$DefaultOpenVisualiser").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsLink"),
                Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$DefaultValueLink").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsLink"),
                Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$IsAggregation").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$AddIsAggregationInInstance").AddEdge(
             LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
             LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex"));
        }

        void CreateSystemMetaBase_Part2()
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MinCardinality").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MinCardinality").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), Empty);


            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MaxCardinality").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MaxCardinality").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), Empty);

            //

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$ExecutableEndPoint").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\ExecutionFlow\Executable"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$ExecutableEndPoint").AddEdge( // XXX ????
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$GraphChangeTrigger").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\ExecutionFlow\GraphChangeTrigger"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$GraphChangeTrigger").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$NoInherit"),
                Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$GraphChangeTrigger").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$NoCopy"),
                Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$GraphChangeTrigger").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Presentation\$Hide"),
                "0");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$GraphChangeTrigger").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Presentation\$Hide"),
                "1");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$VertexEval").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\ExecutionFlow\VertexEval"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$TargetQuery").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\String"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$TargetQuery").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\UserCommand").AddEdge(
               LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
               LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Function"));
        }


        void RootVariableVertexLinksCreate()
        {
            IVertex System = GraphUtil.GetQueryOutFirst(Root, null, "System");

            IVertex Meta = GraphUtil.GetQueryOutFirst(System, null, "Meta");

            IVertex Base = GraphUtil.GetQueryOutFirst(Meta, null, "Base");

            empty = GraphUtil.GetQueryOutFirst(Base, null, "$Empty");

            MinusZero.Instance.empty = empty;

            MinusZero.Instance.Log(0, "RootVariableVertexLinksCreate",
                "Empty store=" + (empty != null && empty.Store != null ? empty.Store.Identifier : "null"));

            IVertex Vertex = GraphUtil.GetQueryOutFirst(Base, null, "Vertex");

            Inherits = GraphUtil.GetQueryOutFirst(Vertex, null, "$Inherits");

            StackFrameInherits = GraphUtil.GetQueryOutFirst(Vertex, null, "$StackFrameInherits");

            dolar = GraphUtil.GetQueryOutFirst(Base, null, "$");
        }

        void CreateSystemMetaZeroUML()
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(sm, null, "{ZeroUML{Type,AtomType,Automata{State{Transition}},Enum{EnumValue},Selector,Class{Attribute{MinValue,MaxValue},Association,Aggregation,$PlatformClassName}}}");

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Selector"), sm, "{$MinCardinality:0,$MaxCardinality:-1}");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute\MinValue").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$MinCardinality"), "0");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute\MinValue").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$MaxCardinality"), "1");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute\MinValue").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute\MinValue").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute\MaxValue").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$MinCardinality"), "0");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute\MaxValue").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$MaxCardinality"), "1");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute\MaxValue").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute\MaxValue").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), Empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Selector").AddEdge(
                null, LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$MinCardinality"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Selector").AddEdge(
                null, LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$MaxCardinality"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Aggregation").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$AddIsAggregationInInstance"), empty);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Aggregation").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$AddIsAggregationInInstance"), empty);

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Enum\EnumValue"), sm, "{$MinCardinality:0,$MaxCardinality:-1}");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Enum\EnumValue").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Enum\EnumValue").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$IsAggregation"), empty);

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Automata\State"), sm, "{$MinCardinality:0,$MaxCardinality:-1}");

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Automata\State\Transition"), sm, "{$MinCardinality:0,$MaxCardinality:-1}");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Automata\State\Transition").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Automata\State"));


            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Type"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class").AddEdge(
                null,
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"));



            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Class\Attribute").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Selector"));
            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Class\Attribute").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$VertexTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Type"));

            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Class\Association").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Selector"));
            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Class\Association").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$VertexTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Class\Aggregation").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Selector"));
            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Class\Aggregation").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$VertexTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));


            // sm.Get(false, @"ZeroUML\Type").AddEdge(sm.Get(false, "*$Inherits"),sm.Get(false, @"Base\Vertex"));    // do not want it at last for now        

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\AtomType").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Type"));
            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Enum").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\AtomType")); // was ZeroUML\Type
            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Automata").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\AtomType"));
        }

        void AddDotNetStaticMethodAsExecutableEndpoint(IVertex baseVertex, string _methodName)
        {
            AddDotNetStaticMethodAsExecutableEndpoint(baseVertex, "m0.ZeroUML.Instructions.BaseInstructions, m0, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null", _methodName);
        }

        void AddDotNetStaticMethodAsExecutableEndpoint(IVertex baseVertex, string _typeName, string _methodName)
        {
            IVertex callableEndPoint = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$ExecutableEndPoint");
            IVertex dotNetEndPoint = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\DotNetStaticMethod");
            IVertex typeName = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\DotNetStaticMethod\DotNetTypeName");
            IVertex methodName = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\DotNetStaticMethod\DotNetMethodName");
            IVertex _is = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$Is");

            IVertex n = baseVertex.AddVertex(callableEndPoint, null);
            n.AddEdge(_is, dotNetEndPoint);
            n.AddVertex(typeName, _typeName);

            n.AddVertex(methodName, _methodName);
        }

        void CreateSystemMetaZeroUML_ZeroCode_part()
        {
            IVertex smu = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML");
            IVertex smzt = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes");
            IVertex smzte = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow");
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            IVertex nse = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\$$NoSequentialExecution");

            IVertex isAggregation = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$IsAggregation");
            IVertex addIsAggregationInInstance = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$AddIsAggregationInInstance");

            // enhance ZeroUML\Class with $InstanceCreationPriority:

            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Class").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$InstanceCreationPriority"),
                null);

            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Automata").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$InstanceCreationPriority"),
                null);

            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Automata\State").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$InstanceCreationPriority"),
                null);

            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Enum").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$InstanceCreationPriority"),
                null);

            LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Enum\EnumValue").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$InstanceCreationPriority"),
                null);

            // "\ " > "\"
            // "|" > ":"
            // "||" > "::"        

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(smu, sm,
                // NextExpression{$MinCardinality:1 ?????? it was like this. maybe on a purpose :) :/
                "{Link{Target{$MinCardinality:1,$MaxCardinality:1}},ExpressionAtom{NextExpression{$MinCardinality:0,$MaxCardinality:1}},Atom" +
                ",PropagateToStackExpression,ZeroOperator" +
                ",SingleOperator{Expression{$MinCardinality:1,$MaxCardinality:1}}" +
                ",DoubleOperator{LeftExpression{$MinCardinality:1,$MaxCardinality:1},RightExpression{$MinCardinality:1,$MaxCardinality:1}}" +
                ",MultiOperator{Expression{$MinCardinality:0,$MaxCardinality:-1}}" +
                ",Query" +
                ",FunctionCall{Target{$MinCardinality:1,$MaxCardinality:1}}" +
                ",MethodCall{Target{$MinCardinality:1,$MaxCardinality:1}},New{Target{$MinCardinality:1,$MaxCardinality:1}}" +
                ",SetIndex,SetCount" +
                ",\"{}\",InnerCreation,EdgeSetAdd,EdgeSetSubstract,+,-,Mul,/,?,\"\\ \",InEdgesSlash,Colon,DoubleColon,DoubleSemicolon,CopySet,MetaToTo,()" +
                ",RedirectLeftEdgesToRightVertices,AddLeftEdgesToRightVertices,AddRightEdgesIntoLeftEdges,DeleteRightVertices,DeleteRightEdgesFromLeftEdges,DeleteRightVerticesFromLeftEdges" +
                ",SetLeftVertexesToFirstRightVertexValue,CopySubgraph,MoveSubraph,CopyAndReplaceSubgraph,MoveAndReplaceSubgraph" +
                ",Equal,ExactEqual,VertexEqual,NotEqual,Negation,And,Or,MoreThan,LessThan,MoreOrEqualThan,LessOrEqualThan" +
                ",Action,Return{Expression{$MinCardinality:0,$MaxCardinality:1}},NextOut{Next{$MinCardinality:0,$MaxCardinality:1}}" +
                ",StackFrameCreator{$$NextAtomRoot:,Type{$$NoSequentialExecution:,$MinCardinality:0,$MaxCardinality:-1}}" +
                ",Variable{$MinCardinality:0,$MaxCardinality:-1,$InstanceCreationPriority:}" +
                ",StackFrameCreatorWithInputOutput{Output{$$NoSequentialExecution:,$MinCardinality:0,$MaxCardinality:1},InputParameter{$$NoSequentialExecution:,$MinCardinality:0,$MaxCardinality:-1}}" +
                ",Function{$$NoSequentialExecution:,$InstanceCreationPriority:},Block{$InstanceCreationPriority:,$EmptyValueInstance:},NamedBlock{$InstanceCreationPriority:}" +
                ",While{Test{$$NoSequentialExecution:,$MinCardinality:1,$MaxCardinality:1},$InstanceCreationPriority:,$EmptyValueInstance:,$EmptyMetaInstance:}" +
                ",ForVertex{Variable{$$NoSequentialExecution:,$MinCardinality:1,$MaxCardinality:1},Set{$$NoSequentialExecution:,$MinCardinality:1,$MaxCardinality:1},$InstanceCreationPriority:,$EmptyValueInstance:,$EmptyMetaInstance:}" +
                ",ForEdge{Variable{$$NoSequentialExecution:,$MinCardinality:1,$MaxCardinality:1},Set{$$NoSequentialExecution:,$MinCardinality:1,$MaxCardinality:1},$InstanceCreationPriority:,$EmptyValueInstance:,$EmptyMetaInstance:}" +
                ",If{Test{$$NoSequentialExecution:,$MinCardinality:1,$MaxCardinality:1},$InstanceCreationPriority:,$EmptyValueInstance:,$EmptyMetaInstance:},Test{Expression{$$NoSequentialExecution:,$MinCardinality:1,$MaxCardinality:1},Case{$MinCardinality:0,$MaxCardinality:-1,$IsAggregation:$Empty},Fallback{$MinCardinality:0,$MaxCardinality:1,$IsAggregation:$Empty},$InstanceCreationPriority:,$EmptyValueInstance:,$EmptyMetaInstance:},Case{Test{$$NoSequentialExecution:,$MinCardinality:1,$MaxCardinality:1},$InstanceCreationPriority:,$EmptyValueInstance:},Fallback{$InstanceCreationPriority:,$EmptyValueInstance:}" +
                ",EmptySet,Constant" +
                ",Execute,Parse,ParseWithLanguage{FormalTextLanguage{$MinCardinality:0,$MaxCardinality:1}},Generate,GenerateWithLanguage{FormalTextLanguage{$MinCardinality:0,$MaxCardinality:1}}" +
                ",CreateView{CreateViewInner},CreateViewInner{FromTriggerQuery{Query},FromTriggerFilter{Value},FromToTransformFunction{Target},ToTriggerQuery{Query},ToTriggerFilter{Value},ToFromTransformFunction{Target}}" +
                ",CreateTrigger{Name,CreateTriggerInner},CreateTriggerInner{ScopeQuery{Query},ChangeTypeFilter{Value},Listener{Target}}" +
                ",CreateHttpMapping{Name,CreateHttpMappingInner},CreateHttpMappingInner{HttpMappingEntry{Action,PathMask,Handler}}" +
                ",this,Stack,Package{$InstanceCreationPriority:}" +
                "}");

            // Link

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Link"), "Link");

            // Block

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Block"), "Block");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "NamedBlock"), "Block");

            // query

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Query"), "QueryOperator");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "\"{}\""), "InnerOperator");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "?"), "QuestionMarkOperator");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "\"\\ \""), "SlashOperator");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "InEdgesSlash"), "InEdgesSlashOperator");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "\"Colon\""), "ColonOperator");

            // edge operators

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "RedirectLeftEdgesToRightVertices"), "RedirectLeftEdgesToRightVertices");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "AddLeftEdgesToRightVertices"), "AddLeftEdgesToRightVertices");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "AddRightEdgesIntoLeftEdges"), "AddRightEdgesIntoLeftEdges");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "DeleteRightVertices"), "DeleteRightVertices");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "DeleteRightEdgesFromLeftEdges"), "DeleteRightEdgesFromLeftEdges");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "DeleteRightVerticesFromLeftEdges"), "DeleteRightVerticesFromLeftEdges");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "SetLeftVertexesToFirstRightVertexValue"), "SetLeftVertexesToFirstRightVertexValue");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "CopySubgraph"), "CopySubgraph");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "MoveSubraph"), "MoveSubraph");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "CopyAndReplaceSubgraph"), "CopyAndReplaceSubgraph");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "MoveAndReplaceSubgraph"), "MoveAndReplaceSubgraph");


            // edge set operators

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "EdgeSetAdd"), "EdgeSetAdd");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "EdgeSetSubstract"), "EdgeSetSubstract");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "SetIndex"), "SetIndex");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "SetCount"), "SetCount");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "EmptySet"), "EmptySet");

            // number algebra operators

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "+"), "Add");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "-"), "Substract");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Mul"), "Multiply");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "/"), "Divide");

            // logic operators

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Equal"), "Equal");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "ExactEqual"), "ExactEqual");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "VertexEqual"), "VertexEqual");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "NotEqual"), "NotEqual");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Negation"), "Negation");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "And"), "And");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Or"), "Or");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "MoreThan"), "MoreThan");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "LessThan"), "LessThan");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "MoreOrEqualThan"), "MoreOrEqualThan");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "LessOrEqualThan"), "LessOrEqualThan");

            // general operators

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "()"), "Bracket");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "FunctionCall"), "FunctionCall");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Return"), "Return");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "ForVertex"), "ForVertex");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "ForEdge"), "ForEdge");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "While"), "While");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "If"), "If");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Test"), "Test");

            // oo operators

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "MethodCall"), "MethodCall");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "New"), "New");

            // stack operators

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Variable"), "CreateStackEdge");

            // vertex creation operators

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleColon"), "DoubleColonOperator");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleSemicolon"), "DoubleSemicolonOperator");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "InnerCreation"), "InnerCreation");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "CopySet"), "CopySet");            
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "MetaToTo"), "MetaToTo");

            // meta

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Execute"), "Execute");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Parse"), "Parse");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Generate"), "Generate");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "ParseWithLanguage"), "Parse");
            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "GenerateWithLanguage"), "Generate");

            // create_view

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateView"), "CreateView");

            // create trigger

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateTrigger"), "CreateTrigger");

            // create http mapping

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateHttpMapping"), "CreateHttpMapping");

            AddDotNetStaticMethodAsExecutableEndpoint(LegacySystem.Graph.EasyVertex.Get(smu, false, "Stack"), "Stack");


            ////////////////////////////////////////////////////////////////////////

            // automata

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Automata").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
              LegacySystem.Graph.EasyVertex.Get(smu, false, "Enum"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Automata\State").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
              LegacySystem.Graph.EasyVertex.Get(smu, false, @"Enum\EnumValue"));

            // method
            IVertex method = LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class").AddVertex(null, "Method");

            method.AddEdge(LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "StackFrameCreatorWithInputOutput"));

            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(method, sm, "{$MinCardinality:0,$MaxCardinality:-1,$InstanceCreationPriority:}");

            // StackFrameCreator
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreator").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));

            // expression inherits
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Constant").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"EmptySet").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Constant"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ZeroOperator").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ExpressionAtom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ExpressionAtom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ExpressionAtom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ExpressionAtom"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Query").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"FunctionCall").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "MultiOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"SetIndex").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "SingleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"SetCount").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "InnerCreation").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "MultiOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "\"{}\"").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "\"{}\"").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "MultiOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"MethodCall").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "MultiOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"New").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "MultiOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"EdgeSetAdd").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"EdgeSetSubstract").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"+").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"-").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "Mul").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"/").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, "Equal").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "ExactEqual").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "VertexEqual").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "NotEqual").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "Negation").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "SingleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "And").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "Or").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "MoreThan").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "LessThan").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "MoreOrEqualThan").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "LessOrEqualThan").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"?").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "\"\\ \"").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "Colon").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleColon").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleSemicolon").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "CopySet").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));            
            LegacySystem.Graph.EasyVertex.Get(smu, false, "MetaToTo").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"()").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "SingleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"RedirectLeftEdgesToRightVertices").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"AddLeftEdgesToRightVertices").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"AddRightEdgesIntoLeftEdges").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"DeleteRightVertices").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"DeleteRightEdgesFromLeftEdges").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"DeleteRightVerticesFromLeftEdges").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"SetLeftVertexesToFirstRightVertexValue").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CopySubgraph").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"MoveSubraph").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CopyAndReplaceSubgraph").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"MoveAndReplaceSubgraph").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleOperator"));


            LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleColon").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "PropagateToStackExpression"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleSemicolon").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "PropagateToStackExpression"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateView").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateViewInner").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "MultiOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateTrigger").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateTriggerInner").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "MultiOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateHttpMapping").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Stack").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));

            // rest inherits
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Action").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Atom"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreatorWithInputOutput").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "StackFrameCreator"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Return").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Return").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Block").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Block").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"Block").AddEdge( 
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package")); // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"NamedBlock").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"NamedBlock").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"NamedBlock").AddEdge( 
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));  // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"While").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"While").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"While").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));  // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"If").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"If").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"If").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));  // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));  // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Case").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut")); // XXX got to think
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Case").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"Case").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));  // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Fallback").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Fallback").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"Fallback").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));  // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForVertex").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForVertex").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForVertex").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));  // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForEdge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "NextOut"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForEdge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Action"));
            /*LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForEdge").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));  // and not StackFrameCreator*/

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Function").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "StackFrameCreatorWithInputOutput"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Execute").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Parse").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Generate").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ZeroOperator"));

            //Link
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Link\Target").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzt, false, @"VertexType"));

            //expression edges
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreatorWithInputOutput\InputParameter").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$VertexTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Type"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator\Expression").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            // $IsAggregation's for expressions
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression").AddEdge(isAggregation, Empty);
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator\Expression").AddEdge(isAggregation, Empty);
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression").AddEdge(isAggregation, Empty);
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression").AddEdge(isAggregation, Empty);
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"FunctionCall\Target").AddEdge(isAggregation, Empty); // XXX
            // 2025.07.21 comment:
            // as we want to have an alignment between FunctionCall and New - we need to have the @@ target specification option
            // that is why we enabled isAggregation here
            //
            // legacy comment:
            // leaving above as it was there for more than 5 years. obviously it is wrong as generation function code
            // in the call place WTF?????

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"MethodCall\Target").AddEdge(isAggregation, Empty); // XXX

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"New\Target").AddEdge(isAggregation, Empty); // XXX

            //rest edges
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Return\Expression").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"NextOut\Next").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            //smu.Get(false, @"FunctionCall\Target").AddEdge(sm.Get(false, @"*$EdgeTarget"), smu.Get(false, @"StackFrameCreator"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"FunctionCall\Target").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom")); // XXX
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"MethodCall\Target").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom")); // XXX
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"New\Target").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom")); // XXX

            //LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreator\Do").AddEdge(
            //LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
            //LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Variable").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$VertexTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Type"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreator\Type").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Type"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreatorWithInputOutput\Output").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Type"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"While\Test").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"If\Test").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test\Expression").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test\Case").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Case"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test\Fallback").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Fallback"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Case\Test").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            // smu.Get(false, @"ForVertex\Variable").AddEdge(sm.Get(false, @"*$EdgeTarget"), smu.Get(false, @"Query")); // better this
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForVertex\Set").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            // smu.Get(false, @"ForEdge\Variable").AddEdge(sm.Get(false, @"*$EdgeTarget"), smu.Get(false, @"Query")); // better this
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForEdge\Set").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            // meta            
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ParseWithLanguage\FormalTextLanguage").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"GenerateWithLanguage\FormalTextLanguage").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Atom"));

            // create_view            

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateView\CreateViewInner").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromTriggerQuery\Query").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzt, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromTriggerFilter\Value").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzte, false, @"GraphChangeFilterEnum"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromToTransformFunction\Target").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzte, false, @"Executable"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToTriggerQuery\Query").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzt, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToTriggerFilter\Value").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzte, false, @"GraphChangeFilterEnum"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToFromTransformFunction\Target").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzte, false, @"Executable"));


            // create trigger

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTrigger\Name").AddEdge(
               LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
               LegacySystem.Graph.EasyVertex.Get(smzt, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTrigger\CreateTriggerInner").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\ChangeTypeFilter\Value").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzte, false, @"GraphChangeFilterEnum"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\ScopeQuery\Query").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzt, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\Listener\Target").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzte, false, @"Executable"));


            // create http mapping

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMapping\CreateHttpMappingInner").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner"));


            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\Action").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzt, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\PathMask").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzt, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\Handler").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smzte, false, @"Executable"));

            //

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ParseWithLanguage\FormalTextLanguage").AddEdge(isAggregation, Empty);
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"GenerateWithLanguage\FormalTextLanguage").AddEdge(isAggregation, Empty);


            // $IsAggregation's for EdgeTargets

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Return\Expression").AddEdge(isAggregation, Empty);
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"NextOut\Next").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Variable").AddEdge(isAggregation, Empty);
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Variable").AddEdge(addIsAggregationInInstance, Empty);
            LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreator\Type").AddEdge(isAggregation, Empty);
            //  smu.Get(false, @"StackFrameCreatorWithInputOutput\Output").AddEdge(isAggregation, Empty); // this - no!            

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"While\Test").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"If\Test").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test\Expression").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"Case\Test").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForVertex\Set").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForEdge\Set").AddEdge(isAggregation, Empty);

            //

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTrigger").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTrigger\Name").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTrigger\CreateTriggerInner").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\ScopeQuery\Query").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\ChangeTypeFilter\Value").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\Listener\Target").AddEdge(isAggregation, Empty);

            //

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateView").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateView\CreateViewInner").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromTriggerQuery\Query").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromTriggerFilter\Value").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromToTransformFunction\Target").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToTriggerQuery\Query").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToTriggerFilter\Value").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToFromTransformFunction\Target").AddEdge(isAggregation, Empty);

            //

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMapping").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMapping\CreateHttpMappingInner").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\Action").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\PathMask").AddEdge(isAggregation, Empty);

            LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\Handler").AddEdge(isAggregation, Empty);


            // package
            IVertex package = LegacySystem.Graph.EasyVertex.Get(smu, false, "Package");

            IVertex link = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Link");

            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "Package"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "Enum"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "Automata"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Variable"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "Function"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "Class"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Method"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "Block"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "NamedBlock"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "While"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "If"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(smu, false, "ForVertex"));

            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\$Import"));
            package.AddEdge(link, LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\$ImportMeta"));
        }

        void CreateSystemFormalTextLanguegeZeroCode_Keywords()
        {
            IVertex zc = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage\ZeroCode");
            IVertex zt = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes");
            IVertex k = zc.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguage\Keywords"), "");


            IVertex smu = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML");
            IVertex smb = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base");
            IVertex smztypes = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes");
            IVertex smzuml = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML");

            IVertex keyword = LegacySystem.Graph.EasyVertex.Get(smb, false, @"$Keyword");
            IVertex keywordGroup = LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordGroup");
            IVertex keywordGroupDefinition = LegacySystem.Graph.EasyVertex.Get(smb, false, @"$KeywordGroupDefinition");

            IVertex kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink = k.AddVertex(keywordGroupDefinition, "ColonEmptyInner2SlashMarkIndexMethodNewLink");
            IVertex kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall = k.AddVertex(keywordGroupDefinition, "ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall"); // stack is here also
            IVertex kgd_ColonEmptyInner2SlashMarkIndexMethod = k.AddVertex(keywordGroupDefinition, "ColonEmptyInner2SlashMarkIndexMethod");
            IVertex kgd_Empty2Inner = k.AddVertex(keywordGroupDefinition, "Empty2Inner");
            IVertex kgd_InnerCreation = k.AddVertex(keywordGroupDefinition, "InnerCreation");
            IVertex kgd_SlashMarkIndexMethod = k.AddVertex(keywordGroupDefinition, "SlashMarkIndexMethod");
            IVertex kgd_SlashMarkIndexMethodInner2 = k.AddVertex(keywordGroupDefinition, "SlashMarkIndexMethodInner2");
            IVertex kgd_Inner = k.AddVertex(keywordGroupDefinition, "Inner");
            IVertex kgd_CreateTriggerInner = k.AddVertex(keywordGroupDefinition, "CreateTriggerInner");
            IVertex kgd_CreateViewInner = k.AddVertex(keywordGroupDefinition, "CreateViewInner");
            IVertex kgd_CreateHttpMappingInner = k.AddVertex(keywordGroupDefinition, "CreateHttpMappingInner");

            IVertex isAggregation = LegacySystem.Graph.EasyVertex.Get(root, false, @"System\Meta\Base\Vertex\$IsAggregation");
            //IVertex empty = LegacySystem.Graph.EasyVertex.Get(root, false, @"System\Meta\Base\$Empty");
            // we wanto to use instance.empty
            IVertex _is = LegacySystem.Graph.EasyVertex.Get(root, false, @"System\Meta\Base\Vertex\$Is");


            IVertex any = k.AddVertex(null, "(?<ANY>)");

            IVertex last = k.AddVertex(null, "(?<LAST>)");

            IVertex emptyKeyword = LegacySystem.Graph.EasyVertex.Get(smb, false, "$$EmptyKeyword");
            IVertex newVertexKeyword = LegacySystem.Graph.EasyVertex.Get(smb, false, "$$NewVertexKeyword");
            IVertex forceNewVertex = LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$ForceNewVertex");
            IVertex linkKeyword = LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LinkKeyword");
            IVertex nonSelfRecursiveParameters = LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$NonSelfRecursiveParameters");

            string anyString = "(?<ANY>)";

            // import meta
            //
            // import meta (?<name>) (?<link>)

            IVertex importMeta = k.AddVertex(keyword, "import (?<name>) (?<link>) meta");
            
            importMeta.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$ImportMeta"), "import[ ]+\"(?<name>.*)\"[ ]+@(?<link>[^ ]+)[ ]+meta[ \\t]*\\r");

            IVertex importMeta_name = importMeta.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$ImportMeta"), "(?<name>)");

            importMeta_name.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$IsLink"), null);

            importMeta_name.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smb, false, @"$ImportMeta"));

            importMeta.AddVertex(last, "(?<link>)");


            // import
            //
            // import (?<name>) (?<link>)

            IVertex import = k.AddVertex(keyword, "import (?<name>) (?<link>)");

            import.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$Import"), "import[ ]+\"(?<name>.*)\"[ ]+@(?<link>[^ ]+)[ \\t]*\\r");

            IVertex import_name = import.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$Import"), "(?<name>)");

            import_name.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$IsLink"), Empty);

            import_name.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smb, false, @"$Import"));

            import.AddVertex(last, "(?<link>)");

            //import.AddVertex(last, "(?<link>)");


            // import direct 
            //
            // import direct  (?<link>)

            IVertex importDirect = k.AddVertex(keyword, "import (?<link>) direct");

            importDirect.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$ImportDirect"), "import[ ]+@(?<link>[^ ]+)[ ]+direct[ \\t]*\\r");

            IVertex importDirect_link = importDirect.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$ImportDirect"), "(?<link>)");


            // import direct meta
            //
            // import direct meta (?<link>)

            IVertex importDirectMeta = k.AddVertex(keyword, "import (?<link>) direct meta");

            importDirectMeta.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$ImportDirectMeta"), "import[ ]+@(?<link>[^ ]+)[ ]+direct[ ]+meta[ \\t]*\\r");

            IVertex importDirectMeta_link = importDirectMeta.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$ImportDirectMeta"), "(?<link>)");


            // comment
            //
            // txt (?<text>)

            IVertex comment = k.AddVertex(keyword, "txt (?<text>)");

            comment.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Description"), "(?<text>)");
              

            // default
            //
            // default (?<expr>)

            IVertex _default = k.AddVertex(keyword, "default (?<expr>)");

            _default.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$DefaultValue"), "(?<expr>)");

            // inherits
            //
            // inherits (?<link>)

            IVertex _inherits = k.AddVertex(keyword, "inherits (?<link>)");

            _inherits.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Inherits"), "(?<link>)");


            // class
            //
            // class (?<name>)

            IVertex _class = k.AddVertex(keyword, "class (?<name>)");

            IVertex class_class = _class.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class"), "(?<name>)");

            class_class.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class"));

            // attribute
            //
            // attribute (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>) <<(?<MinValue>):(?<MaxValue>)>>

            IVertex attribute3 = k.AddVertex(keyword, "attribute (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>) <<(?<MinValue>):(?<MaxValue>)>>");

            IVertex attribute3_attribute = attribute3.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute"), "(?<name>)");

            attribute3_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            IVertex fnv = attribute3_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute\MinValue"), "(?<MinValue>)");

            fnv.AddEdge(forceNewVertex, empty);

            fnv = attribute3_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute\MaxValue"), "(?<MaxValue>)");

            fnv.AddEdge(forceNewVertex, empty);

            fnv = attribute3_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MinCardinality"), "(?<MinCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            fnv = attribute3_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MaxCardinality"), "(?<MaxCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            attribute3_attribute.AddEdge(isAggregation, empty);

            attribute3_attribute.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute"));

            // attribute
            //
            // attribute (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>) 

            IVertex attribute4 = k.AddVertex(keyword, "attribute (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>)");

            IVertex attribute4_attribute = attribute4.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute"), "(?<name>)");

            attribute4_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            fnv = attribute4_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MinCardinality"), "(?<MinCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            fnv = attribute4_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MaxCardinality"), "(?<MaxCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            attribute4_attribute.AddEdge(isAggregation, empty);

            attribute4_attribute.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute"));

            // attribute
            //
            // attribute (?<name>) (?<type>) <<(?<MinValue>):(?<MaxValue>)>>

            IVertex attribute2 = k.AddVertex(keyword, "attribute (?<name>) (?<type>) <<(?<xMinValue>):(?<MaxValue>)>>");

            IVertex attribute2_attribute = attribute2.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute"), "(?<name>)");

            attribute2_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            fnv = attribute2_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute\MinValue"), "(?<xMinValue>)");

            fnv.AddEdge(forceNewVertex, empty);

            fnv = attribute2_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute\MaxValue"), "(?<MaxValue>)");

            fnv.AddEdge(forceNewVertex, empty);

            attribute2_attribute.AddEdge(isAggregation, empty);

            attribute2_attribute.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute"));

            // attribute
            //
            // attribute (?<name>) (?<type>)

            IVertex attribute = k.AddVertex(keyword, "attribute (?<name>) (?<type>)");

            IVertex attribute_attribute = attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute"), "(?<name>)");

            attribute_attribute.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            attribute_attribute.AddEdge(isAggregation, empty);

            attribute_attribute.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Attribute"));

            // variable
            //
            // variable (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>)

            IVertex variable = k.AddVertex(keyword, "variable (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>)");

            IVertex variable_variable = variable.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreator\Variable"), "(?<name>)");

            variable_variable.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            fnv = variable_variable.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MinCardinality"), "(?<MinCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            fnv = variable_variable.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MaxCardinality"), "(?<MaxCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            variable_variable.AddEdge(isAggregation, empty);

            variable_variable.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreator\Variable"));

            // variable
            //
            // variable (?<name>) (?<type>)

            IVertex variable2 = k.AddVertex(keyword, "variable (?<name>) (?<type>)");

            IVertex variable2_variable = variable2.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreator\Variable"), "(?<name>)");

            variable2_variable.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            variable2_variable.AddEdge(isAggregation, empty);

            variable2_variable.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"StackFrameCreator\Variable"));

            // aassociation
            //
            // association (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>)

            IVertex association2 = k.AddVertex(keyword, "association (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>)");

            IVertex association2_association = association2.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Association"), "(?<name>)");

            fnv = association2_association.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MinCardinality"), "(?<MinCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            fnv = association2_association.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MaxCardinality"), "(?<MaxCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            association2_association.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            association2_association.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Association"));

            // aassociation
            //
            // association (?<name>) (?<type>)

            IVertex association = k.AddVertex(keyword, "association (?<name>) (?<type>)");

            IVertex association_association = association.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Association"), "(?<name>)");

            association_association.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            association_association.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Association"));

            // aggregation
            //
            // aggregation (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>)

            IVertex aggregation2 = k.AddVertex(keyword, "aggregation (?<name>) (?<type>) (?<MinCardinality>):(?<MaxCardinality>)");

            IVertex aggregation2_aggregation = aggregation2.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Aggregation"), "(?<name>)");

            fnv = aggregation2_aggregation.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MinCardinality"), "(?<MinCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            fnv = aggregation2_aggregation.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$MaxCardinality"), "(?<MaxCardinality>)");

            fnv.AddEdge(forceNewVertex, empty);

            aggregation2_aggregation.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            aggregation2_aggregation.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Aggregation"));

            aggregation2_aggregation.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$IsAggregation"), empty);

            // aggregation
            //
            // aggregation (?<name>) (?<type>)

            IVertex aggregation = k.AddVertex(keyword, "aggregation (?<name>) (?<type>)");

            IVertex aggregation_aggregation = aggregation.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Aggregation"), "(?<name>)");

            aggregation_aggregation.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<type>)");

            aggregation_aggregation.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Aggregation"));

            aggregation_aggregation.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$IsAggregation"), empty);

            // method
            //
            // method (?<name>) (?<returnType>) [(*(+, +)(?<paramType>) (?<paramName>)*)]

            IVertex method = k.AddVertex(keyword, "method (?<name>) (?<returnType>)((*(+, +)(?<paramType>) (?<paramName>)*))");

            IVertex method_method = method.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Method"), "(?<name>)");

            method_method.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Method"));

            method_method.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Method\Output"), "(?<returnType>)");

            IVertex mmip = method_method.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Method\InputParameter"), "(?<paramName>)");

            mmip.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<paramType>)");

            mmip.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // method
            //
            // method (?<name>) ((*(+, +)(?<paramType>) (?<paramName>)*))

            IVertex method2 = k.AddVertex(keyword, "method (?<name>) ((*(+, +)(?<paramType>) (?<paramName>)*))");

            IVertex method2_method = method2.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Method"), "(?<name>)");

            method2_method.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Method"));

            IVertex m2fip = method2_method.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Class\Method\InputParameter"), "(?<paramName>)");

            m2fip.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<paramType>)");

            m2fip.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // function
            //
            // function (?<name>) (?<returnType>) ((*(+, +)(?<paramType>) (?<paramName>)*))

            IVertex function = k.AddVertex(keyword, "function (?<name>) (?<returnType>)((*(+, +)(?<paramType>) (?<paramName>)*))");

            IVertex function_function = function.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Function"), "(?<name>)");

            function_function.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Function"));

            function_function.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Function\Output"), "(?<returnType>)");

            IVertex ffip = function_function.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Function\InputParameter"), "(?<paramName>)");

            ffip.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<paramType>)");

            ffip.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // function
            //
            // function (?<name>) ((*(+, +)(?<paramType>) (?<paramName>)*))

            IVertex function2 = k.AddVertex(keyword, "function (?<name>) ((*(+, +)(?<paramType>) (?<paramName>)*))");

            IVertex function2_function = function2.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Function"), "(?<name>)");

            function2_function.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Function"));

            IVertex f2fip = function2_function.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Function\InputParameter"), "(?<paramName>)");

            f2fip.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), "(?<paramType>)");

            f2fip.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            /////////////////////////////////////////////////////////
            //
            // graph algebra operators
            //            
            // =  RedirectLeftEdgesToRightVertices
            // += AddLeftEdgesToRightVertices
            // +< AddRightEdgesIntoLeftEdges
            // ~= DeleteRightVertices
            // -< DeleteRightEdgesFromLeftEdges
            // ~< DeleteRightVerticesFromLeftEdges
            // <- SetLeftVertexesToFirstRightVertexValue
            // <<copy<< CopySubgraph
            // <<move<< MoveSubgraph
            // <<copy&replace<< CopyAndReplaceSubgraph
            // <<move&replace<< MoveAndReplaceSubgraph
            //
            ////////////////////////////////////////////////////////            

            // =
            //
            // (?<left>) = (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) =(?<SUB>) (?<right>)", "RedirectLeftEdgesToRightVertices");

            // +=
            //
            // (?<left>) += (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) +=(?<SUB>) (?<right>)", "AddLeftEdgesToRightVertices");

            // +<
            //
            // (?<left>) +< (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) +<(?<SUB>) (?<right>)", "AddRightEdgesIntoLeftEdges");

            // ~=
            //
            // (?<left>) ~= (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) ~=(?<SUB>) (?<right>)", "DeleteRightVertices");

            // -<
            //
            // (?<left>) -< (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) -<(?<SUB>) (?<right>)", "DeleteRightEdgesFromLeftEdges");

            // ~<
            //
            // (?<left>) ~< (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) ~<(?<SUB>) (?<right>)", "DeleteRightVerticesFromLeftEdges");

            // <-
            //
            // (?<left>) <- (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <-(?<SUB>) (?<right>)", "SetLeftVertexesToFirstRightVertexValue");            

            // <<copy<<
            //
            // (?<left>) <<copy<< (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <<copy<<(?<SUB>) (?<right>)", "CopySubgraph");

            // <<move<<
            //
            // (?<left>) <<move<< (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <<move<<(?<SUB>) (?<right>)", "MoveSubraph");

            // <<copy&replace<<
            //
            // (?<left>) <<copy&replace<< (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <<copy&replace<<(?<SUB>) (?<right>)", "CopyAndReplaceSubgraph");

            // <<move&replace<<
            //
            // (?<left>) <<move&replace<< (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <<move&replace<<(?<SUB>) (?<right>)", "MoveAndReplaceSubgraph");

            /////////////////////////////////////////////////////////
            //
            // edge set operators
            //
            ////////////////////////////////////////////////////////

            // <+>
            //
            // (?<left>) <+> (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <+>(?<SUB>) (?<right>)", "EdgeSetAdd");

            // <->
            //
            // (?<left>) <-> (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <->(?<SUB>) (?<right>)", "EdgeSetSubstract");

            // <<X>>
            //
            // <<(?<expr>)>>
            IVertex o_index = k.AddVertex(keyword, "<<(?<expr>)>>");

            o_index.AddEdge(keywordGroup, kgd_SlashMarkIndexMethod);

            o_index.AddEdge(keywordGroup, kgd_SlashMarkIndexMethodInner2);

            o_index.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            o_index.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_index.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex o_index_any = o_index.AddVertex(any, "");

            o_index_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_index_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "SetIndex"));

            o_index_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator\Expression"), "(?<expr>)");

            IVertex o_index_any_targetExpr = o_index_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_index_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_ColonEmptyInner2SlashMarkIndexMethod);

            // <>
            //
            // <>

            IVertex o_setCount = k.AddVertex(keyword, "<>");

            o_setCount.AddEdge(keywordGroup, kgd_SlashMarkIndexMethod);

            o_setCount.AddEdge(keywordGroup, kgd_SlashMarkIndexMethodInner2);

            o_setCount.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            o_setCount.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_setCount.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex o_setCount_any = o_setCount.AddVertex(any, "");

            o_setCount_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_setCount_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "SetCount"));

            // this is error. should be out
            //IVertex o_setCount_any_targetExpr = o_index_any.AddVertex(smu.Get(false, @"ExpressionAtom\NextExpression"), "");

            //o_setCount_any_targetExpr.AddEdge(smb.Get(false, "$$LocalRoot"), kgd_ColonEmptyInner2SlashMarkIndexMethod);

            // ~00
            //
            // ~00

            IVertex o_emptySet = k.AddVertex(keyword, "~00");

            IVertex o_emptySet_any = o_emptySet.AddVertex(any, "");

            o_emptySet_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "EmptySet"));



            /////////////////////////////////////////////////////////
            //
            // algebraic operators
            //
            ////////////////////////////////////////////////////////


            // +
            //
            // (?<left>) + (?<right>)

            IVertex o_plus = k.AddVertex(keyword, "(?<left>) +(?<SUB>) (?<right>)");
            //IVertex o_plus = smuk.AddVertex(keyword, "(?<left>) + (?<right>)");
            IVertex o_plus_any = o_plus.AddVertex(any, "");

            o_plus_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "+"));

            o_plus_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left>)");

            o_plus_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right>)");

            // -
            //
            // (?<left>) - (?<right>)

            IVertex o_minus = k.AddVertex(keyword, "(?<left>) -(?<SUB>) (?<right>)");

            IVertex o_minus_any = o_minus.AddVertex(any, "");

            o_minus_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "-"));

            o_minus_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left>)");

            o_minus_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right>)");

            // *
            //
            // (?<left>) * (?<right>)

            IVertex o_mul = k.AddVertex(keyword, "(?<left>) *(?<SUB>) (?<right>)");

            IVertex o_mul_any = o_mul.AddVertex(any, "");

            o_mul_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Mul"));

            o_mul_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left>)");

            o_mul_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right>)");

            // /
            //
            // (?<left>) / (?<right>)

            IVertex o_div = k.AddVertex(keyword, "(?<left>) /(?<SUB>) (?<right>)");

            IVertex o_div_any = o_div.AddVertex(any, "");

            o_div_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "/"));

            o_div_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left>)");

            o_div_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right>)");

            /////////////////////////////////////////////////////////
            //
            // logic operators
            //
            ////////////////////////////////////////////////////////

            // ==
            //
            // (?<left>) == (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) ==(?<SUB>) (?<right>)", "Equal");

            // ===
            //
            // (?<left>) === (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) ===(?<SUB>) (?<right>)", "ExactEqual");

            // ====
            //
            // (?<left>) ==== (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) ====(?<SUB>) (?<right>)", "VertexEqual");

            // !=
            //
            // (?<left>) != (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) !=(?<SUB>) (?<right>)", "NotEqual");

            // !
            //
            //  !(?<expr>)

            AddSingleOperator(k, smu, smb, keyword, any, "!(?<expr>)", "Negation");

            // &
            //
            // (?<left>) & (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) &(?<SUB>) (?<right>)", "And");

            // |
            //
            // (?<left>) | (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) |(?<SUB>) (?<right>)", "Or");

            // >
            //
            // (?<left>) > (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) >(?<SUB>) (?<right>)", "MoreThan");

            // <
            //
            // (?<left>) < (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <(?<SUB>) (?<right>)", "LessThan");

            // >=
            //
            // (?<left>) >= (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) >=(?<SUB>) (?<right>)", "MoreOrEqualThan");

            // <=
            //
            // (?<left>) <= (?<right>)

            AddDoubleOperator(k, smu, smb, keyword, any, "(?<left>) <=(?<SUB>) (?<right>)", "LessOrEqualThan");


            ////////////////////////////////////////////////////////////////
            //
            // vertex creation operators
            //
            ////////////////////////////////////////////////////////////////

            // !!!!!!!!!!!!!!!!!!!! D O U B L E C O L O N

            // :: /1
            //
            // (?<left_ColonEmptyNew>)||(?<SUB>)(?<right_ColonEmptyNew>)                         

            IVertex o_doubleColon = k.AddVertex(keyword, "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>) :: (?<right_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            //IVertex o_doubleColon = k.AddVertex(keyword, "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLink>)::(?<SUB>)(?<right_ColonEmptyInner2SlashMarkIndexMethodNewLink>)");

            o_doubleColon.AddVertex(nonSelfRecursiveParameters, "");

            IVertex o_doubleColon_any = o_doubleColon.AddVertex(any, "");

            o_doubleColon_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleColon"));

            o_doubleColon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            IVertex o_doubleColon_any_right = o_doubleColon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            IVertex o_doubleColon_any_targetExpr = o_doubleColon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_doubleColon_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_InnerCreation);


            // :: /2
            //
            // ||(?<SUB>)(?<right_ColonEmptyNew>)                         

            IVertex o_doubleColon2 = k.AddVertex(keyword, ":: (?<right_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            //IVertex o_doubleColon2 = k.AddVertex(keyword, "::(?<SUB>)(?<right_ColonEmptyInner2SlashMarkIndexMethodNewLink>)");

            o_doubleColon2.AddVertex(nonSelfRecursiveParameters, "");

            IVertex o_doubleColon2_any = o_doubleColon2.AddVertex(any, "");

            o_doubleColon2_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleColon"));

            IVertex o_doubleColon2_any_right = o_doubleColon2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            IVertex o_doubleColon2_any_targetExpr = o_doubleColon2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_doubleColon2_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_InnerCreation);

            // :: /3
            //
            // (?<left_ColonEmptyNew>)||(?<SUB>)                         

            IVertex o_doubleColon3 = k.AddVertex(keyword, "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>) ::");

            // Vertex o_doubleColon3 = k.AddVertex(keyword, "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLink>)::(?<SUB>)");

            o_doubleColon3.AddVertex(nonSelfRecursiveParameters, "");

            IVertex o_doubleColon3_any = o_doubleColon3.AddVertex(any, "");

            o_doubleColon3_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleColon"));

            o_doubleColon3_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            IVertex o_doubleColon3_any_targetExpr = o_doubleColon3_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_doubleColon3_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_InnerCreation);

            // !!!!!!!!!!!!!!!!!!!! D O U B L E S E M I C O L O N

            // ;; /1
            //
            // (?<left_ColonEmptyNew>);;(?<SUB>)(?<right_ColonEmptyNew>)                         

            IVertex o_doubleSemicolon = k.AddVertex(keyword, "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>) ::> (?<right_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            //IVertex o_doubleSemicolon = k.AddVertex(keyword, "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLink>);;(?<SUB>)(?<right_ColonEmptyInner2SlashMarkIndexMethodNewLink>)");

            o_doubleSemicolon.AddVertex(nonSelfRecursiveParameters, "");

            IVertex o_doubleSemicolon_any = o_doubleSemicolon.AddVertex(any, "");

            o_doubleSemicolon_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleSemicolon"));

            o_doubleSemicolon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            IVertex o_doubleSemicolon_any_right = o_doubleSemicolon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            IVertex o_doubleSemicolon_any_targetExpr = o_doubleSemicolon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_doubleSemicolon_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_InnerCreation);


            // ;; /2
            //
            // ;;(?<SUB>)(?<right_ColonEmptyNew>)                         

            IVertex o_doubleSemicolon2 = k.AddVertex(keyword, "::> (?<right_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            //IVertex o_doubleSemicolon2 = k.AddVertex(keyword, ";;(?<SUB>)(?<right_ColonEmptyInner2SlashMarkIndexMethodNewLink>)");

            o_doubleSemicolon2.AddVertex(nonSelfRecursiveParameters, "");

            IVertex o_doubleSemicolon2_any = o_doubleSemicolon2.AddVertex(any, "");

            o_doubleSemicolon2_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleSemicolon"));

            IVertex o_doubleSemicolon2_any_right = o_doubleSemicolon2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            IVertex o_doubleSemicolon2_any_targetExpr = o_doubleSemicolon2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_doubleSemicolon2_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_InnerCreation);

            // ;; /3
            //
            // (?<left_ColonEmptyNew>);;(?<SUB>)                         

            IVertex o_doubleSemicolon3 = k.AddVertex(keyword, "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>) ::>");

            // Vertex o_doubleSemicolon3 = k.AddVertex(keyword, "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLink>);;(?<SUB>)");

            o_doubleSemicolon3.AddVertex(nonSelfRecursiveParameters, "");

            IVertex o_doubleSemicolon3_any = o_doubleSemicolon3.AddVertex(any, "");

            o_doubleSemicolon3_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "DoubleSemicolon"));

            o_doubleSemicolon3_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall>)");

            IVertex o_doubleSemicolon3_any_targetExpr = o_doubleSemicolon3_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_doubleSemicolon3_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_InnerCreation);

            // !!!!!!!!!!!!!!!!!!!! C O L O N

            // : /1
            //
            // (?<left_Empty2>)|(?<SUB>)(?<right_Empty2>)            

            IVertex o_colon = k.AddVertex(keyword, "(?<left_Empty2Inner>):(?<SUB>)(?<right_Empty2Inner>)");

            o_colon.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_colon.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            o_colon.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            IVertex o_colon_any = o_colon.AddVertex(any, "");

            o_colon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_colon_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Colon"));

            o_colon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left_Empty2Inner>)");

            IVertex o_colon_any_right = o_colon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right_Empty2Inner>)");

            IVertex o_colon_any_targetExpr = o_colon_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_colon_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_SlashMarkIndexMethod);

            // : /2
            //
            // |(?<SUB>)(?<right_Empty2>)            

            IVertex o_colon2 = k.AddVertex(keyword, ":(?<SUB>)(?<right_Empty2Inner>)");

            o_colon2.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_colon2.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            o_colon2.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            IVertex o_colon2_any = o_colon2.AddVertex(any, "");

            o_colon2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_colon2_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Colon"));

            IVertex o_colon2_any_right = o_colon2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right_Empty2Inner>)");

            IVertex o_colon2_any_targetExpr = o_colon2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_colon2_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_SlashMarkIndexMethod);

            // : /3
            //
            // (?<left_Empty2>)|(?<SUB>)            

            IVertex o_colon3 = k.AddVertex(keyword, "(?<left_Empty2Inner>):(?<SUB>)");

            o_colon3.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_colon3.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            o_colon3.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            IVertex o_colon3_any = o_colon3.AddVertex(any, "");

            o_colon3_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_colon3_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Colon"));

            o_colon3_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left_Empty2Inner>)");

            IVertex o_colon3_any_targetExpr = o_colon3_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_colon3_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_SlashMarkIndexMethod);


            // %
            //
            //  %(?<expr>)

            AddSingleOperator(k, smu, smb, keyword, any, "%(?<expr>)", "CopySet");

            LegacySystem.Graph.EasyVertex.Get(k, false, "%(?<expr>)").AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);
            

            // `
            //
            //  `(?<expr>)

            AddSingleOperator(k, smu, smb, keyword, any, "`(?<expr>)", "MetaToTo");

            //////////////////// common

            // []
            //
            // [(*(+, +) (?<expr>)*)]

            IVertex o_call = k.AddVertex(keyword, "(?<target_ColonEmptyInner2SlashMarkIndexMethodNewLink>)[(*(+, +)(?<expr>)*)]");

            o_call.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex o_call_any = o_call.AddVertex(any, "");

            o_call_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "FunctionCall"));

            IVertex o_call_any_target = o_call_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"FunctionCall\Target"), "(?<target_ColonEmptyInner2SlashMarkIndexMethodNewLink>)");

            IVertex o_call_any_param = o_call_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr>)");

            o_call_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // next expression

            IVertex o_call_any_targetExpr = o_call_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_call_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_SlashMarkIndexMethod);

          
            // return
            //
            // return (?<expr>)

            AddSingleOperator(k, smu, smb, keyword, any, "return (?<expr>)", "Return");

            // return
            //
            // return (?<expr>)

            AddKeyword(k, smu, smb, keyword, any, "return", "Return");

            // for vertex
            //
            // for vertex (?<var>) in (?<set>)

            IVertex o_forvertex = k.AddVertex(keyword, "for vertex (?<var>) in (?<set>)");

            IVertex o_forvertex_any = o_forvertex.AddVertex(any, "");

            o_forvertex_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ForVertex"));

            o_forvertex_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForVertex\Variable"), "(?<var>)");

            o_forvertex_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForVertex\Set"), "(?<set>)");

            // for edge
            //
            // for edge (?<var>) in (?<set>)

            IVertex o_foredge = k.AddVertex(keyword, "for edge (?<var>) in (?<set>)");

            IVertex o_foredge_any = o_foredge.AddVertex(any, "");

            o_foredge_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "ForEdge"));

            o_foredge_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForEdge\Variable"), "(?<var>)");

            o_foredge_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ForEdge\Set"), "(?<set>)");

            // while
            //
            // while (?<test>)

            IVertex o_while = k.AddVertex(keyword, "while (?<test>)");

            IVertex o_while_any = o_while.AddVertex(any, "");

            o_while_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "While"));

            o_while_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"While\Test"), "(?<test>)");

            // if
            //
            // if (?<test>)

            IVertex o_if = k.AddVertex(keyword, "if (?<test>)");

            IVertex o_if_any = o_if.AddVertex(any, "");

            o_if_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "If"));

            o_if_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"If\Test"), "(?<test>)");

            // test
            //
            // test (?<test>)

            IVertex o_test = k.AddVertex(keyword, "test (?<expr>)");

            IVertex o_test_any = o_test.AddVertex(any, "");

            o_test_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Test"));

            o_test_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test\Expression"), "(?<expr>)");

            // case
            //
            // case (?<test>)

            IVertex o_case = k.AddVertex(keyword, "case (?<test>)");

            IVertex o_case_any = o_case.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test\Case"), "");

            o_case_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Case"));

            o_case_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Case\Test"), "(?<test>)");

            // fallback
            //
            // fallback

            IVertex o_default = k.AddVertex(keyword, "fallback");

            IVertex o_default_any = o_default.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Test\Fallback"), "");

            o_default_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Fallback"));


            // ()
            //
            // ((?<expr>))

            AddSingleOperator(k, smu, smb, keyword, any, "((?<expr>))", "()");

            LegacySystem.Graph.EasyVertex.Get(k, false, "((?<expr>))").AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            // \
            //
            // \                         

            IVertex o_Slash = k.AddVertex(keyword, @"\");

            o_Slash.AddEdge(keywordGroup, kgd_SlashMarkIndexMethod);

            o_Slash.AddEdge(keywordGroup, kgd_SlashMarkIndexMethodInner2);

            o_Slash.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            o_Slash.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_Slash.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex o_Slash_any = o_Slash.AddVertex(any, "");

            o_Slash_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_Slash_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "\"\\ \""));

            IVertex o_Slash_any_targetExpr = o_Slash_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_Slash_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_ColonEmptyInner2SlashMarkIndexMethod);

            // #
            //
            // #                         

            IVertex o_InSlash = k.AddVertex(keyword, @"#");

            o_InSlash.AddEdge(keywordGroup, kgd_SlashMarkIndexMethod);

            o_InSlash.AddEdge(keywordGroup, kgd_SlashMarkIndexMethodInner2);

            o_InSlash.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            o_InSlash.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_InSlash.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex o_InSlash_any = o_InSlash.AddVertex(any, "");

            o_InSlash_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_InSlash_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "InEdgesSlash"));

            IVertex o_InSlash_any_targetExpr = o_InSlash_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_InSlash_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_ColonEmptyInner2SlashMarkIndexMethod);

            // ?
            //
            // ?                         

            IVertex o_Mark = k.AddVertex(keyword, @" ? ");

            o_Mark.AddEdge(keywordGroup, kgd_SlashMarkIndexMethod);

            o_Mark.AddEdge(keywordGroup, kgd_SlashMarkIndexMethodInner2);

            o_Mark.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            o_Mark.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_Mark.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex o_Mark_any = o_Mark.AddVertex(any, "");

            o_Mark_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_Mark_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "?"));

            IVertex o_Mark_any_targetExpr = o_Mark_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_Mark_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_ColonEmptyInner2SlashMarkIndexMethod);

            // {
            // }
            //
            // {(*\r\n\t(?<expr>)*)\r\n}

            IVertex o_InnerCreation = k.AddVertex(keyword, "{(*\r\n\t(?<expr>)*)\r\n}");

            o_InnerCreation.AddEdge(keywordGroup, kgd_InnerCreation);

            IVertex o_InnerCreation_any = o_InnerCreation.AddVertex(any, anyString);

            o_InnerCreation_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_InnerCreation_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "InnerCreation"));

            IVertex o_InnerCreation_any_param = o_InnerCreation_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr>)");

            o_InnerCreation_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // {} // 2       
            //
            // {(*(+,+)(?<expr>)*)}

            IVertex o_Inner2 = k.AddVertex(keyword, "{(*(+,+)(?<expr>)*)}");

            o_Inner2.AddEdge(keywordGroup, kgd_SlashMarkIndexMethodInner2);

            o_Inner2.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_Inner2.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            o_Inner2.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            IVertex o_Inner2_any = o_Inner2.AddVertex(any, anyString);

            o_Inner2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_Inner2_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "\"{}\""));

            IVertex o_Inner2_any_any_param = o_Inner2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr>)");

            o_Inner2_any_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            IVertex o_Inner2_any_targetExpr = o_Inner2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_Inner2_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_SlashMarkIndexMethod);


            // {} // 1
            //
            // {(*(+,+)(?<expr>)*)}

            IVertex o_Inner = k.AddVertex(keyword, "{(*(+,+)(?<expr1>)*)}");

            o_Inner.AddEdge(keywordGroup, kgd_Inner);
            o_Inner.AddEdge(keywordGroup, kgd_Empty2Inner);

            IVertex o_Inner_any = o_Inner.AddVertex(any, anyString);

            o_Inner_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_Inner_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"), LegacySystem.Graph.EasyVertex.Get(smu, false, "\"{}\""));

            IVertex o_Inner_any_any_param = o_Inner_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr1>)");

            o_Inner_any_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);


            // ""
            //
            // "\"(?<value>)\""

            IVertex newValueKeyword = k.AddVertex(keyword, "\"(?<value>)\"");

            newValueKeyword.AddVertex(newVertexKeyword, "");

            newValueKeyword.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            newValueKeyword.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex newValueKeyword_any = newValueKeyword.AddVertex(any, "(?<value>)");

            // IVertex newValueKeyword_any_targetExpr = newValueKeyword_any.AddVertex(smu.Get(false, @"ExpressionAtom\NextExpression"), "");

            // newValueKeyword_any_targetExpr.AddEdge(smb.Get(false, "$$LocalRoot"), kgd_InnerCreation);


            // E M P T Y :) K E Y W O R D 1
            //
            //

            IVertex empty1Keyword = k.AddVertex(keyword, "(?<value>)");

            empty1Keyword.AddVertex(emptyKeyword, "");

            empty1Keyword.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            empty1Keyword.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            empty1Keyword.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            IVertex empty1Keyword_any = empty1Keyword.AddVertex(any, "(?<value>)");

            empty1Keyword_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            empty1Keyword_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Query"));

            IVertex empty1Keyword_any_targetExpr = empty1Keyword_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            empty1Keyword_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_SlashMarkIndexMethodInner2);

            // E M P T Y :) K E Y W O R D 2
            //
            //

            IVertex empty2Keyword = k.AddVertex(keyword, "(?<value>)");

            empty2Keyword.AddVertex(emptyKeyword, "");

            empty2Keyword.AddEdge(keywordGroup, kgd_Empty2Inner);

            IVertex empty2Keyword_any = empty2Keyword.AddVertex(any, "(?<value>)");

            empty2Keyword_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Query"));

            IVertex empty2Keyword_any_targetExpr = empty2Keyword_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            empty2Keyword_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_Inner);

            // @
            //
            // @(?<value>)

            IVertex at = k.AddVertex(keyword, "@(?<value>)");

            at.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            at.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            at.AddVertex(linkKeyword, "");

            IVertex at_at = at.AddVertex(any, "");

            at_at.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Link"));

            at_at.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Link\Target"), "(?<value>)");

            //////////////////// meta

            // execute
            //
            // execute((?<expr>))

            AddSingleOperator(k, smu, smb, keyword, any, "execute (?<expr>)", "Execute");

            // parse
            //
            // parse((?<expr>))

            IVertex o_parse = k.AddVertex(keyword, "parse (?<expr>)");

            IVertex o_parse_any = o_parse.AddVertex(any, "");

            o_parse_any.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Parse"));

            o_parse_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator\Expression"), "(?<expr>)");

            // parse
            //
            // parse (?<language>) ((?<expr>))

            IVertex o_parse2 = k.AddVertex(keyword, "parse (?<expr>) with (?<language>)");

            IVertex o_parse2_any = o_parse2.AddVertex(any, "");

            o_parse2_any.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"ParseWithLanguage"));

            o_parse2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ParseWithLanguage\FormalTextLanguage"), "(?<language>)");

            o_parse2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator\Expression"), "(?<expr>)");

            // generate
            //
            // generate((?<expr>))

            IVertex o_generate = k.AddVertex(keyword, "generate (?<expr>)");

            IVertex o_generate_any = o_generate.AddVertex(any, "");

            o_generate_any.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Generate"));

            o_generate_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator\Expression"), "(?<expr>)");

            // generate
            //
            // generate (?<language>) ((?<expr>))

            IVertex o_generate2 = k.AddVertex(keyword, "generate (?<expr>) with (?<language>)");

            IVertex o_generate2_any = o_generate2.AddVertex(any, "");

            o_generate2_any.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"GenerateWithLanguage"));

            o_generate2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator\Expression"), "(?<expr>)");

            o_generate2_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"GenerateWithLanguage\FormalTextLanguage"), "(?<language>)");


            //////////////////// oo

            // new 
            //
            // new (?<expr>))

            IVertex o_new = k.AddVertex(keyword, "new (?<target_ColonEmptyInner2SlashMarkIndexMethodNewLink>)[(*(+, +)(?<expr>)*)]");

            IVertex o_new_any = o_new.AddVertex(any, "");

            o_new_any.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"New"));

            o_new_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"New\Target"), "(?<target_ColonEmptyInner2SlashMarkIndexMethodNewLink>)");

            IVertex o_new_any_param = o_new_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr>)");

            o_new_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"), Empty);

            // .[]
            //
            // [(*(+, +) (?<expr>)*)]

            IVertex o_methodCall = k.AddVertex(keyword, ".(?<target_ColonEmptyInner2SlashMarkIndexMethodNewLink>)[(*(+, +)(?<expr>)*)]");

            o_methodCall.AddEdge(keywordGroup, kgd_SlashMarkIndexMethod);

            o_methodCall.AddEdge(keywordGroup, kgd_SlashMarkIndexMethodInner2);

            o_methodCall.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethod);

            o_methodCall.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLink);

            o_methodCall.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex o_methodCall_any = o_methodCall.AddVertex(any, "");

            o_methodCall_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_methodCall_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "MethodCall"));

            IVertex o_methodCall_any_target = o_methodCall_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MethodCall\Target"), "(?<target_ColonEmptyInner2SlashMarkIndexMethodNewLink>)");

            IVertex o_methodCall_any_param = o_methodCall_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr>)");

            o_methodCall_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // next expression

            IVertex o_methodCall_any_targetExpr = o_methodCall_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            o_methodCall_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_SlashMarkIndexMethod);

            // namedblock 
            //
            // namedblock (?<name>))

            IVertex o_block = k.AddVertex(keyword, "namedblock (?<name>)");

            IVertex o_block_base = o_block.AddVertex(any, "(?<name>)");

            o_block_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"NamedBlock"));

            // block 
            //
            // block

            IVertex o_block_no_name = k.AddVertex(keyword, "block");

            IVertex o_block_no_name_base = o_block_no_name.AddVertex(any, "");

            o_block_no_name_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Block"));

            // package
            //
            // package

            IVertex o_package = k.AddVertex(keyword, "package (?<name>)");

            IVertex o_package_base = o_package.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Package"), "(?<name>)");

            o_package_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Package"));

            // create trigger
            //
            // create trigger (?<name>)

            IVertex o_create_trigger = k.AddVertex(keyword, "create trigger (?<name>)");

            IVertex o_create_trigger_base = o_create_trigger.AddVertex(any, "");

            o_create_trigger_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTrigger"));

            o_create_trigger_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTrigger\Name"), "(?<name>)");

            IVertex o_create_trigger_CreateTriggerInner = o_create_trigger_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTrigger\CreateTriggerInner"), "");

            o_create_trigger_CreateTriggerInner.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$LocalRoot"), kgd_CreateTriggerInner);

            // CreateTriggerInner
            //
            // {
            // }
            //
            // {(*\r\n\t(?<expr>)*)\r\n}

            IVertex o_CreateTriggerInner = k.AddVertex(keyword, "{(*\r\n\t(?<expr_CreateTriggerInner>)*)\r\n}");

            o_CreateTriggerInner.AddEdge(keywordGroup, kgd_CreateTriggerInner);

            IVertex o_CreateTriggerInner_any = o_CreateTriggerInner.AddVertex(any, "");

            o_CreateTriggerInner_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_CreateTriggerInner_any.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateTriggerInner"));

            IVertex o_CreateTriggerInner_any_param = o_CreateTriggerInner_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr_CreateTriggerInner>)");

            o_CreateTriggerInner_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // trigger query
            //
            // query (?<query>)

            IVertex o_trigger_query = k.AddVertex(keyword, "query (?<query>)");

            o_trigger_query.AddEdge(keywordGroup, kgd_CreateTriggerInner);

            IVertex o_trigger_query_base = o_trigger_query.AddVertex(any, "");

            o_trigger_query_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\ScopeQuery"));

            o_trigger_query_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\ScopeQuery\Query"), "(?<query>)");

            // trigger filter
            //
            // filter (?<filter>)

            IVertex o_trigger_filter = k.AddVertex(keyword, "filter (?<filter>)");

            o_trigger_filter.AddEdge(keywordGroup, kgd_CreateTriggerInner);

            IVertex o_trigger_filter_base = o_trigger_filter.AddVertex(any, "");

            o_trigger_filter_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\ChangeTypeFilter"));

            o_trigger_filter_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\ChangeTypeFilter\Value"), "(?<filter>)");

            // trigger listener
            //
            // listener (?<listener>)

            IVertex o_trigger_listener = k.AddVertex(keyword, "listener (?<listener>)");

            o_trigger_listener.AddEdge(keywordGroup, kgd_CreateTriggerInner);

            IVertex o_trigger_listener_base = o_trigger_listener.AddVertex(any, "");

            o_trigger_listener_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\Listener"));

            o_trigger_listener_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateTriggerInner\Listener\Target"), "(?<listener>)");

            // create view
            //
            // create view (?<name>)

            IVertex o_create_view = k.AddVertex(keyword, "create view");

            IVertex o_create_view_base = o_create_view.AddVertex(any, "");

            o_create_view_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateView"));

            IVertex o_create_view_CreateViewInner = o_create_view_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateView\CreateViewInner"), "");

            o_create_view_CreateViewInner.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$LocalRoot"), kgd_CreateViewInner);

            // CreateViewInner
            //
            // {
            // }
            //
            // {(*\r\n\t(?<expr>)*)\r\n}

            IVertex o_CreateViewInner = k.AddVertex(keyword, "{(*\r\n\t(?<expr_CreateViewInner>)*)\r\n}");

            o_CreateViewInner.AddEdge(keywordGroup, kgd_CreateViewInner);

            IVertex o_CreateViewInner_any = o_CreateViewInner.AddVertex(any, "");

            o_CreateViewInner_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_CreateViewInner_any.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateViewInner"));

            IVertex o_CreateViewInner_any_param = o_CreateViewInner_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr_CreateViewInner>)");

            o_CreateViewInner_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // from query

            IVertex o_from_query = k.AddVertex(keyword, "from query (?<query>)");

            o_from_query.AddEdge(keywordGroup, kgd_CreateViewInner);

            IVertex o_from_query_base = o_from_query.AddVertex(any, "");

            o_from_query_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromTriggerQuery"));

            o_from_query_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromTriggerQuery\Query"), "(?<query>)");

            // from filter

            IVertex o_from_trigger_filter = k.AddVertex(keyword, "from filter (?<filter>)");

            o_from_trigger_filter.AddEdge(keywordGroup, kgd_CreateViewInner);

            IVertex o_from_trigger_filter_base = o_from_trigger_filter.AddVertex(any, "");

            o_from_trigger_filter_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromTriggerFilter"));

            o_from_trigger_filter_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromTriggerFilter\Value"), "(?<filter>)");

            // from to transform (?<listener>)

            IVertex o_from_to_transform = k.AddVertex(keyword, "from to transform (?<listener>)");

            o_from_to_transform.AddEdge(keywordGroup, kgd_CreateViewInner);

            IVertex o_from_to_transform_base = o_from_to_transform.AddVertex(any, "");

            o_from_to_transform_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromToTransformFunction"));

            o_from_to_transform_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\FromToTransformFunction\Target"), "(?<listener>)");

            // to query

            IVertex o_to_query = k.AddVertex(keyword, "to query (?<query>)");

            o_to_query.AddEdge(keywordGroup, kgd_CreateViewInner);

            IVertex o_to_query_base = o_to_query.AddVertex(any, "");

            o_to_query_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToTriggerQuery"));

            o_to_query_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToTriggerQuery\Query"), "(?<query>)");

            // to filter

            IVertex o_to_trigger_filter = k.AddVertex(keyword, "to filter (?<filter>)");

            o_to_trigger_filter.AddEdge(keywordGroup, kgd_CreateViewInner);

            IVertex o_to_trigger_filter_base = o_to_trigger_filter.AddVertex(any, "");

            o_to_trigger_filter_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToTriggerFilter"));

            o_to_trigger_filter_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToTriggerFilter\Value"), "(?<filter>)");

            // to from transform (?<listener>)

            IVertex o_to_from_transform = k.AddVertex(keyword, "to from transform (?<listener>)");

            o_to_from_transform.AddEdge(keywordGroup, kgd_CreateViewInner);

            IVertex o_to_from_transform_base = o_to_from_transform.AddVertex(any, "");

            o_to_from_transform_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToFromTransformFunction"));

            o_to_from_transform_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateViewInner\ToFromTransformFunction\Target"), "(?<listener>)");

            // create http mapping
            //
            // create http mapping (?<name>)

            IVertex o_create_http_mapping = k.AddVertex(keyword, "create http mapping (?<name>)");

            IVertex o_create_http_mapping_base = o_create_http_mapping.AddVertex(any, "");

            o_create_http_mapping_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMapping"));

            o_create_http_mapping_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMapping\Name"), "(?<name>)");

            IVertex o_create_http_mapping_CreateHttpMappingInner = o_create_http_mapping_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMapping\CreateHttpMappingInner"), "");

            o_create_http_mapping_CreateHttpMappingInner.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$LocalRoot"), kgd_CreateHttpMappingInner);

            // CreateHttpMappingInner
            //
            // {
            // }
            //
            // {(*\r\n\t(?<expr>)*)\r\n}

            IVertex o_CreateHttpMappingInner = k.AddVertex(keyword, "{(*\r\n\t(?<expr_CreateHttpMappingInner>)*)\r\n}");

            o_CreateHttpMappingInner.AddEdge(keywordGroup, kgd_CreateHttpMappingInner);

            IVertex o_CreateHttpMappingInner_any = o_CreateHttpMappingInner.AddVertex(any, "");

            o_CreateHttpMappingInner_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$StartInLocalRoot"), "");

            o_CreateHttpMappingInner_any.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, "CreateHttpMappingInner"));

            IVertex o_CreateHttpMappingInner_any_param = o_CreateHttpMappingInner_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"MultiOperator\Expression"), "(?<expr_CreateHttpMappingInner>)");

            o_CreateHttpMappingInner_any_param.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);

            // http mapping

            IVertex o_http_mapping = k.AddVertex(keyword, "mapping (?<action>) (?<pathmask>) (?<handler>)");

            o_http_mapping.AddEdge(keywordGroup, kgd_CreateHttpMappingInner);

            IVertex o_http_mapping_base = o_http_mapping.AddVertex(any, "");

            o_http_mapping_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry"));

            o_http_mapping_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\Action"), "(?<action>)");

            o_http_mapping_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\PathMask"), "(?<pathmask>)");

            o_http_mapping_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"CreateHttpMappingInner\HttpMappingEntry\Handler"), "(?<handler>)");

            // $stack
            //
            // $stack

            IVertex stack = k.AddVertex(keyword, "$stack");

            stack.AddEdge(keywordGroup, kgd_ColonEmptyInner2SlashMarkIndexMethodNewLinkBracketCopyFunctionCall);

            IVertex stack_any = stack.AddVertex(any, "");

            stack_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, "Stack"));
            
            // next expression

            IVertex stack_any_targetExpr = stack_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"ExpressionAtom\NextExpression"), "");

            stack_any_targetExpr.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, "$$LocalRoot"), kgd_SlashMarkIndexMethod);


            // ENUM

            // enum
            //
            // enum (?<name>) {(*(+, +)(?<value>)*)}

            IVertex o_enum = k.AddVertex(keyword, "enum (?<name>) {(*(+, +)(?<value>)*)}");

            IVertex o_enum_base = o_enum.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Enum"), "(?<name>)");

            System_FormalTextLanguage_ZeroCode_Keywords_enum_base = o_enum_base;

            o_enum_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$DndAlwaysCopy"), "");

            o_enum_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$ForceLinkInEdgeTargetInEdge"), "");

            o_enum_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smzuml, false, @"Enum"));

            o_enum_base.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), LegacySystem.Graph.EasyVertex.Get(smztypes, false, @"VertexType"));



            IVertex o_enum_value = o_enum_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Enum\EnumValue"), "(?<value>)");            

            o_enum_value.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"$$KeywordManyRoot"),
                Empty);            

            // STATE MACHINE

            // automata

            IVertex o_automata = k.AddVertex(keyword, "automata (?<name>)");

            IVertex o_automata_base = o_automata.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Automata"), "(?<name>)");

            o_automata_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Automata"));

            System_FormalTextLanguage_ZeroCode_Keywords_automata_base = o_automata_base;

            o_automata_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$DndAlwaysCopy"), "");

            o_automata_base.AddVertex(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$ForceLinkInEdgeTargetInEdge"), "");

            o_automata_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smzuml, false, @"Enum"));

            o_automata_base.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$EdgeTarget"), LegacySystem.Graph.EasyVertex.Get(smztypes, false, @"VertexType"));


            // state

            IVertex o_state = k.AddVertex(keyword, "state (?<name>)");

            IVertex o_state_base = o_state.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Automata\State"), "(?<name>)");

            o_state_base.AddEdge(_is, LegacySystem.Graph.EasyVertex.Get(smu, false, @"Automata\State"));

            // transition

            IVertex o_transition = k.AddVertex(keyword, "transition (?<state>)");

            IVertex o_transition_base = o_transition.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"Automata\State\Transition"), "(?<state>)");
        }

        IVertex System_FormalTextLanguage_ZeroCode_Keywords_enum_base;
        IVertex System_FormalTextLanguage_ZeroCode_Keywords_automata_base;

        void CreateSystemFormalTextLanguegeZeroCode_Keywords_2()
        {
            System_FormalTextLanguage_ZeroCode_Keywords_enum_base
                .AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$DefaultEditVisualiser"), LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Visualiser\ListAndEnum"));

            System_FormalTextLanguage_ZeroCode_Keywords_automata_base
                .AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$DefaultEditVisualiser"), LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Visualiser\ListAndEnum"));
        }

        private static void AddDoubleOperator(IVertex k, IVertex smu, IVertex smb, IVertex keyword, IVertex any, string text, string _is)
        {
            IVertex o_copy = k.AddVertex(keyword, text);

            IVertex o_copy_any = o_copy.AddVertex(any, "");

            o_copy_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, _is));

            o_copy_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\LeftExpression"), "(?<left>)");

            o_copy_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"DoubleOperator\RightExpression"), "(?<right>)");
        }

        private static void AddSingleOperator(IVertex k, IVertex smu, IVertex smb, IVertex keyword, IVertex any, string text, string _is)
        {
            IVertex o_copy = k.AddVertex(keyword, text);

            IVertex o_copy_any = o_copy.AddVertex(any, "");

            o_copy_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, _is));

            o_copy_any.AddVertex(LegacySystem.Graph.EasyVertex.Get(smu, false, @"SingleOperator\Expression"), "(?<expr>)");
        }

        private static void AddKeyword(IVertex k, IVertex smu, IVertex smb, IVertex keyword, IVertex any, string text, string _is)
        {
            IVertex o_copy = k.AddVertex(keyword, text);

            IVertex o_copy_any = o_copy.AddVertex(any, "");

            o_copy_any.AddEdge(LegacySystem.Graph.EasyVertex.Get(smb, false, @"Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(smu, false, _is));
        }

        public void DefaultFormalTextLanguageVertexSetup()
        {
            IVertex System = GraphUtil.GetQueryOutFirst(Root, null, "System");
            IVertex FormalTextLanguage = GraphUtil.GetQueryOutFirst(System, null, "FormalTextLanguage");

            _DefaultFormalTextLanguage = GraphUtil.GetQueryOutFirst(FormalTextLanguage, null, "ZeroCode");

            MinusZero.Instance._DefaultFormalTextLanguage = DefaultFormalTextLanguage;
        }

        void CreateSystemFormalTextLanguageZeroCodeBase()
        {
            IVertex ftl = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguage");
            IVertex dftlp = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage").AddVertex(null, "DefaultFormalTextLanguageProcessing");

            IVertex zcb = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage").AddVertex(ftl, "ZeroCodeBase");

            zcb.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguage"));

            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "CRLFoperator"), @"{");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "MetaSeparator"), ":");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "CodeGraphVertexPrefix"), "<");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "CodeGraphVertexSuffix"), ">");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "LineContinuationPrefix"), "^");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "CodeGraphLinkPrefix"), "@");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "CodeGraphLinkKeywordPrefix"), "@@");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "NewVertexPrefix"), "\"");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "NewVertexSuffix"), "\"");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "EscapedSequencePrefix"), "\'");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "EscapedSequenceSuffix"), "\'");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "EscapeCharacter"), "%");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "SetIndexPrefix"), "<<");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "SetIndexPostfix"), ">>");
            zcb.AddVertex(LegacySystem.Graph.EasyVertex.Get(ftl, false, "QuerySlash"), "\\");
            zcb.AddEdge(LegacySystem.Graph.EasyVertex.Get(ftl, false, "NextAtomEdge"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\NextOut\Next"));

            IVertex CodeViewTimeLinkKeywordPart = LegacySystem.Graph.EasyVertex.Get(ftl, false, "CodeViewTimeLinkKeywordPart");

            zcb.AddVertex(CodeViewTimeLinkKeywordPart, "\\");
            zcb.AddVertex(CodeViewTimeLinkKeywordPart, "{");
            zcb.AddVertex(CodeViewTimeLinkKeywordPart, "}");
            zcb.AddVertex(CodeViewTimeLinkKeywordPart, ":");
            zcb.AddVertex(CodeViewTimeLinkKeywordPart, "::");
            zcb.AddVertex(CodeViewTimeLinkKeywordPart, "<<");
            zcb.AddVertex(CodeViewTimeLinkKeywordPart, ">>");
            zcb.AddVertex(CodeViewTimeLinkKeywordPart, ",");

        }

        public void DecorateWithDotNetStaticMethod(IVertex baseVertex, string _typeName, string _methodName)
        {
            baseVertex.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\DotNetStaticMethod"));

            baseVertex.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\DotNetStaticMethod\DotNetTypeName"), _typeName);

            baseVertex.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\DotNetStaticMethod\DotNetMethodName"), _methodName);
        }

        void CreateSystemFormalTextLanguageZeroCode()
        {
            IVertex zc = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguage"), "ZeroCode");

            DefaultFormalTextLanguageVertexSetup();

            zc.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage\ZeroCodeBase"));


            IVertex b = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base");

            IVertex di = zc.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguage\DefaultImports"), "");

            //

            IVertex DirectMeta = VertexOperations.AddInstance(b, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\$ImportMeta"));

            DirectMeta.Value = "$ImportDirectMeta";

            DirectMeta.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$IsLink"), Empty);

            di.AddEdge(DirectMeta, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeFilterEnum"));

            di.AddEdge(DirectMeta, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base"));

            di.AddEdge(DirectMeta, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML"));

            di.AddEdge(DirectMeta, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex"));

            di.AddEdge(DirectMeta, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes"));

            di.AddEdge(DirectMeta, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow"));

            di.AddEdge(DirectMeta, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage"));

            di.AddEdge(DirectMeta, Root); // ROOT

            //

            IVertex Direct = VertexOperations.AddInstance(b, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\$Import"));

            Direct.Value = "$ImportDirect";

            Direct.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$IsLink"), Empty);

            //di.AddEdge(Direct, Root); // :O) now its hanging XXX

            //

            IVertex System = VertexOperations.AddInstance(di, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\$ImportMeta"));

            System.Value = "System";

            System.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$IsLink"), Empty);

            di.AddEdge(System, LegacySystem.Graph.EasyVertex.Get(Root, false, @"System"));

            //   ZeroCodeViewGraphChange         

            IVertex view = zc.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguage\FormalTextLanguageView"),
                "ZeroCodeView");

            IVertex graphChangeTrigger = view.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$GraphChangeTrigger"),
                "ZeroCodeViewGraphChange");

            graphChangeTrigger.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\$Is"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeTrigger"));

            graphChangeTrigger.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeTrigger\ChangeTypeFilter"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeFilterEnum\OnlyNonTransactedRootVertexEvents"));

            graphChangeTrigger.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeTrigger\ChangeTypeFilter"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeFilterEnum\MetaEdgeAdded"));

            graphChangeTrigger.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeTrigger\ChangeTypeFilter"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeFilterEnum\MetaEdgeRemoved"));

            IVertex listener = graphChangeTrigger.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\ExecutionFlow\GraphChangeTrigger\Listener"),
                "ZeroCodeViewListener");

            DecorateWithDotNetStaticMethod(listener,
                "m0.ZeroCode.ZeroCodeView, m0, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",
                "ZeroCodeViewListener");

        }

        void AddFormalTextLanguageProcessing(string name,
            string parserTypeName,
            string parserMethod,
            string generatorTypeName,
            string generatorMethod,
            IVertex firstParameter,
            IVertex secondParameter)
        {
            IVertex ftl = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage");
            
            IVertex ftlp_v = ftl.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguageProcessing"),
                name);

            ftlp_v.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\$Is"),
                LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguageProcessing"));


            IVertex generate_v = ftlp_v.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguageProcessing\GeneratorHandler"),
                "Generate");

            AddDotNetStaticMethodAsExecutableEndpoint(generate_v, generatorTypeName, generatorMethod);

            IVertex parse_v = ftlp_v.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguageProcessing\ParserHandler"),
               "Parse");

            AddDotNetStaticMethodAsExecutableEndpoint(parse_v, parserTypeName, parserMethod);

            if (firstParameter != null)
                ftlp_v.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguageProcessing\LanguageParameterFirst"),
                    firstParameter);

            if (secondParameter != null)
                ftlp_v.AddEdge(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\FormalTextLanguageProcessing\LanguageParameterSecond"),
                    secondParameter);
        }

        void CreateFormalTextLanguageProcessing()
        {
            IVertex zc = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage\ZeroCode");
            IVertex dftlp = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage\DefaultFormalTextLanguageProcessing");

            IVertex ftl = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\FormalTextLanguage");

            foreach (IEdge e in LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes\CodeRepresentationEnum"))
            {
                if (e.Meta.Value.ToString() != "EnumValue")
                    continue;

                AddFormalTextLanguageProcessing("ZeroCode_" + e.To.ToString(),
                     "m0.ZeroCode.ZeroCodeEngine, m0, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",
                     "Parse_Processing",
                     "m0.ZeroCode.ZeroCodeEngine, m0, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",
                     "Generate_Processing",
                     zc,
                     e.To);
            }

            ftl.AddEdge(dftlp, LegacySystem.Graph.EasyVertex.Get(ftl, false, "ZeroCode_VertexAndManyLines"));
        }
        void AddAttribute(IVertex baseVertex, string name, int MinCardinality, int MaxCardinality, IVertex edgeTarget)
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            IVertex atr = baseVertex.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Attribute"), name);

            atr.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MinCardinality"), MinCardinality);

            atr.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MaxCardinality"), MaxCardinality);

            atr.AddEdge(LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"), edgeTarget);
        }

        void AddAssociation(IVertex baseVertex, string name, int MinCardinality, int MaxCardinality, IVertex edgeTarget)
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            IVertex atr = baseVertex.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Association"), name);

            atr.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MinCardinality"), MinCardinality);

            atr.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MaxCardinality"), MaxCardinality);

            atr.AddEdge(LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"), edgeTarget);
        }

        void AddAggregation(IVertex baseVertex, string name, int MinCardinality, int MaxCardinality, IVertex edgeTarget)
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            IVertex atr = baseVertex.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class\Aggregation"), name);

            atr.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MinCardinality"), MinCardinality);

            atr.AddVertex(LegacySystem.Graph.EasyVertex.Get(sm, false, @"Base\Vertex\$MaxCardinality"), MaxCardinality);

            atr.AddEdge(LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"), edgeTarget);
        }

        void CreateSystemMetaZeroTypes_Part1()
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");


            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(sm, sm, "{ZeroTypes{AtomType:String{$DndAlwaysCopy:},AtomType:Integer{$DndAlwaysCopy:},AtomType:Decimal{$DndAlwaysCopy:},AtomType:Float{$DndAlwaysCopy:}," +
                "AtomType:Boolean{$DndAlwaysCopy:},Type:VertexType{$DndAlwaysCopy:}," +
                "Class:Edge{$DndAlwaysCopy:,Association:From{$MinCardinality:0,$MaxCardinality:1}," +
                "Association:Meta{$MinCardinality:1,$MaxCardinality:1},Association:To{$MinCardinality:1,$MaxCardinality:1}}," +
                "Class:DateTime{$DndAlwaysCopy:,Attribute:Year{$MinCardinality:1,$MaxCardinality:1},Attribute:Month{$MinCardinality:1,$MaxCardinality:1},Attribute:Day{$MinCardinality:1,$MaxCardinality:1},Attribute:Hour{$MinCardinality:1,$MaxCardinality:1},Attribute:Minute{$MinCardinality:1,$MaxCardinality:1},Attribute:Second{$MinCardinality:1,$MaxCardinality:1},Attribute:Millisecond{$MinCardinality:1,$MaxCardinality:1}}," +
                "Class:TimeSpan{$DndAlwaysCopy:,Attribute:Year{$MinCardinality:1,$MaxCardinality:1},Attribute:Month{$MinCardinality:1,$MaxCardinality:1},Attribute:Day{$MinCardinality:1,$MaxCardinality:1},Attribute:Hour{$MinCardinality:1,$MaxCardinality:1},Attribute:Minute{$MinCardinality:1,$MaxCardinality:1},Attribute:Second{$MinCardinality:1,$MaxCardinality:1},Attribute:Millisecond{$MinCardinality:1,$MaxCardinality:1}}," +
                "Class:FormalTextLanguage," +
                "Enum:EnumBase{$DndAlwaysCopy:,$ForceLinkInEdgeTargetInEdge:,}," +
                "Class:HasBaseEdge{Attribute:BaseEdge{$MinCardinality:1,$MaxCardinality:1}}," +
                "Class:HasSelectedEdges{Attribute:SelectedEdges{$MinCardinality:1,$MaxCardinality:1,$DefaultValue:},Attribute:ShowSelectedEdgesBaseEdge{$MinCardinality:1,$MaxCardinality:1,$DefaultValue:False}}," +
                "Class:HasFilter{Attribute:FilterQuery{$MinCardinality:0,$MaxCardinality:1}}," +
                "Class:HasExecutableVertex{Attribute:ExecutableVertex{$MinCardinality:1,$MaxCardinality:1}}," +
                "Class:Exception{$DndAlwaysCopy:,Attribute:CodeEdge{$MinCardinality:0,$MaxCardinality:1},Attribute:DataEdge{$MinCardinality:0,$MaxCardinality:-1},Attribute:Where{$MinCardinality:0,$MaxCardinality:1},Attribute:Type{$MinCardinality:0,$MaxCardinality:1},Attribute:What{$MinCardinality:1,$MaxCardinality:1}}," +
                "Class:FormalTextLanguageProcessing{Attribute:ParserHandler{$MinCardinality:0,$MaxCardinality:1},Attribute:GeneratorHandler{$MinCardinality:0,$MaxCardinality:1},Aggregation:LanguageParameterFirst{$MinCardinality:0,$MaxCardinality:1},Aggregation:LanguageParameterSecond{$MinCardinality:0,$MaxCardinality:1}}," +
                "Class:TextToken{Attribute:IsBold,Attribute:IsItalic}," +
                "Enum:ExceptionLevelEnum{EnumValue:Trace,EnumValue:Debug,EnumValue:Info,EnumValue:Warning,EnumValue:Error,EnumValue:Fatal}," +
                "Enum:CodeRepresentationEnum{EnumValue:EdgeOneLine,EnumValue:LinearizedManyLines,EnumValue:ManyLinesExcludingParent,EnumValue:VertexAndManyLines,EnumValue:EdgeAndManyLines}}}");

            // TextToken

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TextToken\IsBold").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Boolean"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TextToken\IsItalic").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Boolean"));

            // FormalTextLanguage

            IVertex FormalTextLanguage = LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\FormalTextLanguage");

            FormalTextLanguage.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\Base\Vertex\MetaEdge"),
                "FormalTextLanguageView");


            IVertex vertexType = LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType");

            AddAggregation(FormalTextLanguage, "DefaultImports", 0, 1, vertexType);
            AddAggregation(FormalTextLanguage, "Keywords", 0, 1, vertexType);

            AddAttribute(FormalTextLanguage, "CRLFoperator", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "MetaSeparator", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "CodeGraphVertexPrefix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "CodeGraphVertexSuffix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "LineContinuationPrefix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "CodeGraphLinkPrefix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "CodeGraphLinkKeywordPrefix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "NewVertexPrefix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "NewVertexSuffix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "EscapedSequencePrefix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "EscapedSequenceSuffix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "EscapeCharacter", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "SetIndexPrefix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "SetIndexPostfix", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "QuerySlash", 1, 1, vertexType);
            AddAttribute(FormalTextLanguage, "NextAtomEdge", 1, 1, vertexType);

            AddAttribute(FormalTextLanguage, "CodeViewTimeLinkKeywordPart", 0, -1, vertexType);
            AddAttribute(FormalTextLanguage, "ViewToken", 0, -1, LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TextToken"));


            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\String").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\AtomType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\AtomType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Decimal").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\AtomType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Float").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\AtomType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Boolean").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\AtomType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Type"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Edge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\EnumBase").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Enum"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasBaseEdge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasSelectedEdges").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasExecutableVertex").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasFilter").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\EnumBase").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime\Year").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime\Month").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime\Day").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime\Hour").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime\Minute").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime\Second").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime\Millisecond").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan\Year").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan\Month").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan\Day").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan\Hour").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan\Minute").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan\Second").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan\Millisecond").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Edge\From").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Edge\Meta").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Edge\To").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasBaseEdge\BaseEdge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Edge"));

            HasBaseEdge_BaseEdge_section = LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasBaseEdge\BaseEdge").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Section"), "Base");

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasSelectedEdges\SelectedEdges").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasSelectedEdges\SelectedEdges").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Section"), HasBaseEdge_BaseEdge_section);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasSelectedEdges\ShowSelectedEdgesBaseEdge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Boolean"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasSelectedEdges\ShowSelectedEdgesBaseEdge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Section"), HasBaseEdge_BaseEdge_section);

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasFilter\FilterQuery").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\String"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasExecutableVertex\ExecutableVertex").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\ExceptionLevelEnum").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\EnumBase"));

            // exception

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Exception\DataEdge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Edge"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Exception\CodeEdge").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Edge"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Exception\Type").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\ExceptionLevelEnum"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Exception\What").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\String"));

            // FormalTextLanguageProceeing

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\FormalTextLanguageProcessing\ParserHandler").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\ExecutionFlow\Executable"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\FormalTextLanguageProcessing\GeneratorHandler").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\ExecutionFlow\Executable"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\FormalTextLanguageProcessing\LanguageParameterFirst").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType"));

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\FormalTextLanguageProcessing\LanguageParameterSecond").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\VertexType"));

            //

            LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\CodeRepresentationEnum").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\EnumBase"));
        }

        void CreateSystemMetaZeroTypes_Part2() {

            // DateTime

            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            string typeDateTime = "m0.ZeroTypes.DateTime, m0, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";

            IVertex DateTime_class = LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\DateTime");

            AddMethod(DateTime_class, "DateTime", typeDateTime, "DateTime_constructor", null, new TypeName[] {
                new TypeName("year", "Integer", 1, 1),
                new TypeName("month", "Integer", 1, 1),
                new TypeName("day", "Integer", 1, 1),
                new TypeName("hour", "Integer", 1, 1),
                new TypeName("minute", "Integer", 1, 1),
                new TypeName("second", "Integer", 1, 1),
                new TypeName("milisecond", "Integer", 1, 1),
            });
            AddMethod(DateTime_class, "IsLaterThan", typeDateTime, "IsLaterThan", "Boolean", new TypeName[] { new TypeName("dateTime", "DateTime", 1, 1) });
            AddMethod(DateTime_class, "IsEarlierThan", typeDateTime, "IsEarlierThan", "Boolean", new TypeName[] { new TypeName("dateTime", "DateTime", 1, 1) });
            AddMethod(DateTime_class, "IsEqual", typeDateTime, "IsEqual", "Boolean", new TypeName[] { new TypeName("dateTime", "DateTime", 1, 1) });            
            AddMethod(DateTime_class, "Add", typeDateTime, "Add", "Boolean", new TypeName[] { new TypeName("timeSpan", "TimeSpan", 1, 1) });
            AddMethod(DateTime_class, "Subtract", typeDateTime, "Subtract", "Boolean", new TypeName[] { new TypeName("timeSpan", "TimeSpan", 1, 1) });

            // TimeSpan

            string typeTimeSpan = "m0.ZeroTypes.TimeSpan, m0, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";

            IVertex TimeSpan_class = LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TimeSpan");

            AddMethod(TimeSpan_class, "TimeSpan", typeTimeSpan, "TimeSpan_constructor", null, new TypeName[] {
                new TypeName("year", "Integer", 1, 1),
                new TypeName("month", "Integer", 1, 1),
                new TypeName("day", "Integer", 1, 1),
                new TypeName("hour", "Integer", 1, 1),
                new TypeName("minute", "Integer", 1, 1),
                new TypeName("second", "Integer", 1, 1),
                new TypeName("milisecond", "Integer", 1, 1),
            });
        }

        void CreateSystemMetaZeroTypes_UX()
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            IVertex smz = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes");


            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(smz, sm, "{UX{"
                + "Class:Color{Attribute:Red{MinValue:0,MaxValue:255,$DefaultValue:0,$MinCardinality:1,$MaxCardinality:1},Attribute:Green{MinValue:0,MaxValue:255,$DefaultValue:0,$MinCardinality:1,$MaxCardinality:1},Attribute:Blue{MinValue:0,MaxValue:255,$DefaultValue:0,$MinCardinality:1,$MaxCardinality:1},Attribute:Opacity{MinValue:0,MaxValue:255,$MinCardinality:0,$MaxCardinality:1}}"
                + ",Class:HasColor{Attribute:Color{$MinCardinality:0,$MaxCardinality:1}}"
                + ",Class:Item{Aggregation:Item{$MinCardinality:0,$MaxCardinality:-1},Aggregation:VolatileItem{$MinCardinality:0,$MaxCardinality:-1}}"
                + ",Class:UXItem{Attribute:Scale{$MinCardinality:1,$MaxCardinality:1,$DisplayLarger:,$DefaultValue:100},Attribute:DesignMode{$MinCardinality:0,$MaxCardinality:1},Attribute:Size{$MinCardinality:0,$MaxCardinality:1},Attribute:Position{$MinCardinality:0,$MaxCardinality:1},Attribute:Layout{$MinCardinality:0,$MaxCardinality:1},Attribute:BackgroundColor{$MinCardinality:0,$MaxCardinality:1},Attribute:ForegroundColor{$MinCardinality:0,$MaxCardinality:1},Attribute:BorderColor{$MinCardinality:0,$MaxCardinality:1},Attribute:BorderSize{MinValue:0,MaxValue:10,$MinCardinality:0,$MaxCardinality:1},Attribute:Gap{$MinCardinality:0,$MaxCardinality:1},Aggregation:Decorator{$MinCardinality:0,$MaxCardinality:-1},Association:UXTemplate{$MinCardinality:0,$MaxCardinality:1}}"
                + ",Class:UXContainer{Association:NewItemUXTemplate{$MinCardinality:0,$MaxCardinality:1},Attribute:IsExpanded{$MinCardinality:1,$MaxCardinality:1,$DefaultValue:True},Attribute:CollapsedSize{$MinCardinality:0,$MaxCardinality:1},Attribute:ExpandedSize{$MinCardinality:0,$MaxCardinality:1},Attribute:SubItemsNotVisible{$MinCardinality:0,$MaxCardinality:1},Attribute:HasMiniatures{$MinCardinality:1,$MaxCardinality:1,$DefaultValue:True}}"
                + ",Class:Size{Attribute:Width,Attribute:Height}"
                + ",Class:Position{Attribute:X,Attribute:Y}"
                + ",Enum:LayoutTypeEnum{EnumValue:Vertical,EnumValue:Horizontal,EnumValue:Wrap,EnumValue:Manual,EnumValue:Auto,EnumValue:Hidden}"
                + "}}");

            // TextToken UPDATE

            IVertex TextToken = LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\TextToken");

            AddAttribute(TextToken, "Color", 0, 1, LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Color"));
            
            //

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Color").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"), LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Color\Red").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));
            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Color\Green").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));
            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Color\Blue").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));
            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Color\Opacity").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\HasColor").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Is"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroUML\Class"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\HasColor\Color").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Color"));

            // Item

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Item").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasBaseEdge"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Item\Item").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Item"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Item\VolatileItem").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Item"));

            // UXItem

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Item"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\Scale").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Integer"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\Scale").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*MinValue"), 0);

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\Scale").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*MaxValue"), 200);

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\Size").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Size"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\DesignMode").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Boolean"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\Position").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Position"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\Layout").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\LayoutTypeEnum"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\BackgroundColor").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Color"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\ForegroundColor").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Color"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\BorderColor").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Color"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\BorderSize").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Float"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\Gap").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Float"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXItem\Decorator").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\UXItem"));

            // UXContainer

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXContainer").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\UXItem"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXContainer").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\HasSelectedEdges"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXContainer\IsExpanded").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Boolean"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXContainer\CollapsedSize").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Size"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXContainer\ExpandedSize").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\UX\Size"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXContainer\SubItemsNotVisible").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Boolean"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\UXContainer\HasMiniatures").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Boolean"));

            // Size

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Size\Width").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Float"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Size\Height").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Float"));


            // Position

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Position\X").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Float"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\Position\Y").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\Float"));

            // LayoutTypeEnum

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"UX\LayoutTypeEnum").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(sm, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(sm, false, @"ZeroTypes\EnumBase"));
        }

        void CreateSystemMetaZeroTypesExecutionFlow_Part1()
        {
            IVertex sm = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta");

            IVertex smuml = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML");

            IVertex smz = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes");

            IVertex smze = smz.AddVertex(LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML\Package"),
                "ExecutionFlow");


            m0.LegacySystem.Util.GeneralUtil.ParseAndExcute(smze, sm, "{Enum:GraphChangeEnum{EnumValue:ValueChange,EnumValue:OutputEdgeAdded,EnumValue:OutputEdgeRemoved,EnumValue:InputEdgeAdded,EnumValue:InputEdgeRemoved,EnumValue:MetaEdgeRemoved,EnumValue:MetaEdgeAdded,EnumValue:OutputEdgeDisposed}"
                + ",Enum:GraphChangeFilterEnum{EnumValue:FilterOutRootVertexEvents,EnumValue:OnlyNonTransactedRootVertexEvents}"
                + ",Class:EventTrigger{Association:Listener{$MinCardinality:0,$MaxCardinality:-1}}"
                + ",Class:Event{Association:Trigger{$MinCardinality:1,$MaxCardinality:1},Association:Source{$MinCardinality:0,$MaxCardinality:1}}"
                + ",Class:GraphChangeTrigger{$Hide:0,$Hide:1,Attribute:ScopeQuery{$MinCardinality:0,$MaxCardinality:-1},Association:ChangeTypeFilter{$MinCardinality:0,$MaxCardinality:-1}}"
                + ",Class:GraphChangeEvent{Attribute:ChangedVertex{$MinCardinality:0,$MaxCardinality:1},Attribute:Type{$MinCardinality:1,$MaxCardinality:1},Attribute:OldValue{$MinCardinality:0,$MaxCardinality:1},Attribute:NewValue{$MinCardinality:0,$MaxCardinality:1},Attribute:Edge{$MinCardinality:0,$MaxCardinality:1}}"
                + ",Class:Executable"
                + ",Class:Delegate{Attribute:Object{$MinCardinality:1,$MaxCardinality:1},Attribute:Method{$MinCardinality:1,$MaxCardinality:1}}"
                + ",Class:DotNetStaticMethod{Attribute:DotNetTypeName{$MinCardinality:1,$MaxCardinality:1},Attribute:DotNetMethodName{$MinCardinality:1,$MaxCardinality:1}}"
                + ",Class:DotNetDelegate{Attribute:DotNetDelegatePointer{$MinCardinality:1,$MaxCardinality:1}}"
                + ",Class:VertexEval"
                + ",Class:View{Attribute:FromTriggerQuery{$MinCardinality:0,$MaxCardinality:-1},Association:FromTriggerFilter{$MinCardinality:0,$MaxCardinality:-1},Association:FromToTransformFunction{$MinCardinality:0,$MaxCardinality:-1},Attribute:ToTriggerQuery{$MinCardinality:0,$MaxCardinality:-1},Association:ToTriggerFilter{$MinCardinality:0,$MaxCardinality:-1},Association:ToFromTransformFunction{$MinCardinality:0,$MaxCardinality:-1}}"
                + "}");

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEnum").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(smz, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smz, false, @"EnumBase"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeFilterEnum").AddEdge(
             LegacySystem.Graph.EasyVertex.Get(smz, false, "*$Inherits"),
             LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEnum"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"EventTrigger\Listener").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smze, false, @"Executable"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"Event\Trigger").AddEdge(
             LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
             LegacySystem.Graph.EasyVertex.Get(smze, false, @"EventTrigger"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"Event\Source").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeTrigger").AddEdge(
             LegacySystem.Graph.EasyVertex.Get(smz, false, "*$Inherits"),
             LegacySystem.Graph.EasyVertex.Get(smze, false, @"EventTrigger"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeTrigger\ScopeQuery").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeTrigger\ChangeTypeFilter").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeFilterEnum"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEvent").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$Inherits"),
              LegacySystem.Graph.EasyVertex.Get(smze, false, @"Event"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEvent\ChangedVertex").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEvent\Type").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEnum"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEvent\OldValue").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEvent\NewValue").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeEvent\Edge").AddEdge(
                 LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
                 LegacySystem.Graph.EasyVertex.Get(smz, false, @"Edge"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"Delegate").AddEdge(
                  LegacySystem.Graph.EasyVertex.Get(smz, false, "*$Inherits"),
                 LegacySystem.Graph.EasyVertex.Get(smze, false, @"Executable"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"Delegate\Object").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"Delegate\Method").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"DotNetStaticMethod").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, "*$Inherits"),
                LegacySystem.Graph.EasyVertex.Get(smze, false, @"Executable"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"DotNetStaticMethod\DotNetTypeName").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"String"));
            LegacySystem.Graph.EasyVertex.Get(smze, false, @"DotNetStaticMethod\DotNetMethodName").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"DotNetDelegate").AddEdge(
                  LegacySystem.Graph.EasyVertex.Get(smz, false, "*$Inherits"),
                  LegacySystem.Graph.EasyVertex.Get(smze, false, @"Executable"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"DotNetDelegate\DotNetDelegatePointer").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            // view

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"View\FromTriggerQuery").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"View\FromTriggerFilter").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeFilterEnum"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"View\FromToTransformFunction").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smze, false, @"Executable"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"View\ToTriggerQuery").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"String"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"View\ToTriggerFilter").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smze, false, @"GraphChangeFilterEnum"));

            LegacySystem.Graph.EasyVertex.Get(smze, false, @"View\ToFromTransformFunction").AddEdge(
                LegacySystem.Graph.EasyVertex.Get(smz, false, @"*$EdgeTarget"),
                LegacySystem.Graph.EasyVertex.Get(smze, false, @"Executable"));
        }

        void CreateSystemMetaZeroTypesExecutionFlow_Part2()
        {
            IVertex smuml = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroUML");

            IVertex smz = LegacySystem.Graph.EasyVertex.Get(Root, false, @"System\Meta\ZeroTypes");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\EventTrigger").AddVertex(
                 LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method"),
                 "Fire");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\EventTrigger\Fire").AddVertex(
                 LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\InputParameter"),
                 "event");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\EventTrigger\Fire\event").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\Event"));

            // CreateViewMetaEdgeAdded

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow").AddVertex(
                 LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Function"),
                 "CreateViewMetaEdgeAdded");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\CreateViewMetaEdgeAdded").AddVertex(
                 LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\InputParameter"),
                 "event");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\CreateViewMetaEdgeAdded\event").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\Event"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\CreateViewMetaEdgeAdded\event").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MinCardinality"),
                "0");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\CreateViewMetaEdgeAdded\event").AddVertex(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MaxCardinality"),
              "-1");

            // GenericEventHandler

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow").AddVertex(
                 LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Function"),
                 "GenericEventHandler");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\GenericEventHandler").AddVertex(
                 LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\InputParameter"),
                 "event");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\GenericEventHandler\event").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\Event"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\GenericEventHandler\event").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MinCardinality"),
                "0");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\GenericEventHandler\event").AddVertex(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MaxCardinality"),
              "-1");

            // ViewGenericTransformFunction

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow").AddVertex(
                 LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Function"),
                 "ViewGenericTransformFunction");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction").AddVertex(
                 LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\InputParameter"),
                 "viewEvent");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\viewEvent").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\Event"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\viewEvent").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MinCardinality"),
                "0");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\viewEvent").AddVertex(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MaxCardinality"),
              "-1");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\InputParameter"),
                "from");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\from").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\from").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MinCardinality"),
                "1");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\from").AddVertex(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MaxCardinality"),
              "1");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\InputParameter"),
                "meta");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\meta").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\meta").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MinCardinality"),
                "1");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\meta").AddVertex(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MaxCardinality"),
              "1");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\InputParameter"),
                "to");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\to").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\to").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MinCardinality"),
                "1");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\ViewGenericTransformFunction\to").AddVertex(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$MaxCardinality"),
              "1");

            // object GetValue

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method"),
                "GetValue");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval\GetValue").AddEdge(
                Is, LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method"));            

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval\GetValue").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\Output"), LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            // SetValue(object value)

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method"),
                "SetValue");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval\SetValue").AddEdge(
                Is, LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method"));

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval\SetValue").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method\InputParameter"),
                "value");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval\SetValue\value").AddEdge(
              LegacySystem.Graph.EasyVertex.Get(smz, false, "*$EdgeTarget"),
              LegacySystem.Graph.EasyVertex.Get(smz, false, @"VertexType"));

            // IList<IEdge> GetOutEdges

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval").AddVertex(
                LegacySystem.Graph.EasyVertex.Get(smuml, false, @"Class\Method"),
                "GetOutEdges");

            LegacySystem.Graph.EasyVertex.Get(smz, false, @"ExecutionFlow\VertexEval\GetOutEdges").AddEdge(
