using m0.Foundation;
using m0.Graph;
using m0.Util;
using m0.ZeroCode.Helpers;
using m0.ZeroTypes;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace m0.ZeroCode
{
    public class ZeroCodeView
    {
        static FormalTextLanguageDictinaries dict = DictionariesForFormalTextLanguageFactory.Get(
            MinusZero.Instance.Root.Get(false, @"System\FormalTextLanguage\ZeroCode"));

        // WHO USES:
        // - Text2GraphProcessing.CodeViewProcess

        // Linear exection form => Next based execution form
        // Vertexes are moved
        static public INoInEdgeInOutVertexVertex ZeroCodeViewListener(IExecution exe)
        {
            if(exe.Stack.Get(false, @"event:\Type:MetaEdgeRemoved") != null)
            {
                IVertex from = exe.Stack.Get(false, @"event:\Edge:\From:");

                LinearExecutionForm_to_NextBasedExecutionForm_ProcessGraph(from);
            }

            return null;
        }

        static public void LinearExecutionForm_to_NextBasedExecutionForm_ProcessGraph(IVertex v)
        {
            IList<IEdge> edgeMetaHavingNext = new List<IEdge>();

            foreach (IEdge e in v)
            {
                bool metaHasNextEdge = false;

                if (e.Meta != MinusZero.Instance.Empty)
                    continue;

                foreach (IEdge e_is in InstructionHelpers.GetAllIs(e.To))
                    if (dict.instructions_HasNextEdge.Contains(e_is.To))
                    {
                        metaHasNextEdge = true;
                        break;
                    }
                
                if (metaHasNextEdge)
                    edgeMetaHavingNext.Add(e);
            }

            IEdge addingBase = null;
            bool wasFirst = false;

            foreach (IEdge e in edgeMetaHavingNext)
            {
                if (!wasFirst)
                {
                    addingBase = e;
                    wasFirst = true;
                }
                else
                {
                    addingBase.To.AddEdge(dict.NextAtomMeta, e.To);
                    v.DeleteEdge(e);
                    addingBase = e;
                }
            }

            foreach (IEdge e in v)
                if (e.Meta.Value.ToString() != "$Is"
                    //&& e.Meta != dict.NextAtomMeta
                    && !VertexOperations.IsLink(e))
                    LinearExecutionForm_to_NextBasedExecutionForm_ProcessGraph(e.To);
        }


        /////////////////////////////////////////////////////////////////////////////

        static public IList<IEdge> LinearizeVertex(IVertex v)
        {            
            IList<IEdge> linearizedList = new List<IEdge>();

            foreach (IEdge e in v.OutEdgesRaw)
                if (e.Meta != dict.NextAtomMeta)
                    linearizedList.Add(e);

            foreach (IEdge e in v.OutEdgesRaw)
                if (e.Meta != dict.NextAtomMeta)
                    AddNextEdges(linearizedList, e.To);

            return linearizedList;
        }

        static void AddNextEdges(IList<IEdge> linearizedList, IVertex v)
        {
            foreach(IEdge e in v)
                if(e.Meta == dict.NextAtomMeta)
                {
                    //IEdge ee = new EasyEdge(e.From, MinusZero.Instance.Empty, e.To);

                    linearizedList.Add(e);                    

                    AddNextEdges(linearizedList, e.To);
                }
        }

        // WHO USES:
        // - Graph2TextProcessing.prepareBaseEdge

        // Next based execution form => Linear exection form
        // Vertexes are moved?

        static public IVertex NextBasedExecutionForm_to_LinearExecutionForm_ProcessGraph(IVertex sourceBaseVertex) // for future use cases ming return pairDict also (as a ref)
        {
            IDictionary<IVertex, IVertex> sourceLinerizedDict = new Dictionary<IVertex, IVertex>();
            IList<IVertex> beenList = new List<IVertex>();

            IList<IVertex> subGraph =
                GraphUtil.GetSubGraphWithoutLinksAsList(sourceBaseVertex)
                    .ToList();
            HashSet<IVertex> importedTargets =
                GetImportedTargetsToPreserve(
                    subGraph,
                    out HashSet<IVertex> namedImportNameVertices);

            foreach (IVertex v in subGraph) {
                IVertex v_new = MinusZero.Instance.CreateTempVertex();

                v_new.Value = v.Value;

                sourceLinerizedDict.Add(v, v_new);
            }
            

            return LinearizeGraph_Reccurent(
                sourceBaseVertex,
                sourceLinerizedDict,
                importedTargets,
                namedImportNameVertices,
                new Dictionary<IVertex, bool>(),
                beenList);
        }

        static HashSet<IVertex> GetImportedTargetsToPreserve(
            IList<IVertex> sourceSubGraph,
            out HashSet<IVertex> namedImportNameVertices)
        {
            HashSet<IVertex> importedTargets =
                new HashSet<IVertex>();
            namedImportNameVertices = new HashSet<IVertex>();

            foreach (IVertex vertex in sourceSubGraph)
                foreach (IEdge edge in vertex.OutEdgesRaw)
                {
                    if (GeneralUtil.CompareStrings(
                            edge.Meta,
                            "$ImportDirect") ||
                        GeneralUtil.CompareStrings(
                            edge.Meta,
                            "$ImportDirectMeta"))
                    {
                        importedTargets.Add(edge.To);
                    }
                    else if (GeneralUtil.CompareStrings(
                                 edge.Meta,
                                 "$Import") ||
                             GeneralUtil.CompareStrings(
                                 edge.Meta,
                                 "$ImportMeta"))
                    {
                        namedImportNameVertices.Add(edge.To);
                    }
                }

            foreach (IVertex vertex in sourceSubGraph)
                foreach (IEdge edge in vertex.OutEdgesRaw)
                    if (namedImportNameVertices.Contains(edge.Meta))
                        importedTargets.Add(edge.To);

            return importedTargets;
        }

        static bool IsImportEdge(
            IEdge edge,
            ISet<IVertex> namedImportNameVertices)
        {
            if (edge?.Meta == null)
                return false;

            if (GeneralUtil.CompareStrings(edge.Meta, "$ImportDirect") ||
                GeneralUtil.CompareStrings(edge.Meta, "$ImportDirectMeta") ||
                GeneralUtil.CompareStrings(edge.Meta, "$Import") ||
                GeneralUtil.CompareStrings(edge.Meta, "$ImportMeta"))
                return true;

            return namedImportNameVertices != null &&
                namedImportNameVertices.Contains(edge.Meta);
        }

        static bool ImportedTargetContainsNextAtom(
            IVertex target,
            Dictionary<IVertex, bool> nextAtomByImportedTarget)
        {
            if (target == null)
                return false;

            if (nextAtomByImportedTarget.TryGetValue(target, out bool containsNextAtom))
                return containsNextAtom;

            containsNextAtom = ContainsNextAtomWithoutLinks(target);
            nextAtomByImportedTarget[target] = containsNextAtom;
            return containsNextAtom;
        }

        static bool ContainsNextAtomWithoutLinks(IVertex root)
        {
            HashSet<IVertex> visited = new HashSet<IVertex>();
            Stack<IVertex> pending = new Stack<IVertex>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                IVertex current = pending.Pop();

                if (current == null || !visited.Add(current))
                    continue;

                foreach (IEdge edge in current.OutEdgesRaw)
                {
                    if (edge.Meta == dict.NextAtomMeta)
                        return true;

                    if (edge.To != null &&
                        (edge.Meta == null || !VertexOperations.IsLink(edge)))
                        pending.Push(edge.To);
                }
            }

            return false;
        }

        static IVertex LinearizeGraph_Reccurent(
            IVertex sourceVertex,
            IDictionary<IVertex, IVertex> sourceLinerizedDict,
            ISet<IVertex> importedTargets,
            ISet<IVertex> namedImportNameVertices,
            Dictionary<IVertex, bool> nextAtomByImportedTarget,
            IList<IVertex> beenList)
        {
            if (!sourceLinerizedDict.ContainsKey(sourceVertex))
                return sourceVertex;

            if (beenList.Contains(sourceVertex))
                return sourceVertex;

            beenList.Add(sourceVertex);

            IVertex linearizedVertex = sourceLinerizedDict[sourceVertex];

            foreach(IEdge e in LinearizeVertex(sourceVertex))
            {
                IVertex linearizedMeta = null;

                if (e.Meta == dict.NextAtomMeta)
                    linearizedMeta = MinusZero.Instance.Empty;
                else
                {
                    if (sourceLinerizedDict.ContainsKey(e.Meta))
                        linearizedMeta = sourceLinerizedDict[e.Meta];
                    else
                        linearizedMeta = e.Meta;
                }

                IVertex linearizedTo;
                bool targetIsImported = importedTargets.Contains(e.To);
                bool isImportEdge = IsImportEdge(e, namedImportNameVertices);
                bool targetContainsNextAtom =
                    targetIsImported &&
                    ImportedTargetContainsNextAtom(
                        e.To,
                        nextAtomByImportedTarget);
                bool keepImportedOriginal =
                    targetIsImported &&
                    (isImportEdge || !targetContainsNextAtom);

                if (VertexOperations.IsLink_OldVersion(e) ||
                    keepImportedOriginal ||
                    !sourceLinerizedDict.ContainsKey(e.To))
                    linearizedTo = e.To;
                else
                    linearizedTo = sourceLinerizedDict[e.To];

                if (VertexOperations.CanCopy_ByMeta(linearizedMeta))
                    linearizedVertex.AddEdge(linearizedMeta, linearizedTo);

                LinearizeGraph_Reccurent(
                    e.To,
                    sourceLinerizedDict,
                    importedTargets,
                    namedImportNameVertices,
                    nextAtomByImportedTarget,
                    beenList);
            }

            return linearizedVertex;
        }

        /////////////////////////////////////////////////////////////////////////////

        static public void GraphDebug(IVertex v, string fileName)
        {
            StringBuilder file = new StringBuilder();

            file.Append(v);

            GraphDebug_reccurent(1, v, file);

            File.WriteAllText(fileName, file.ToString());
        }

        static void GraphDebug_reccurent(int level, IVertex v, StringBuilder file)
        {
            string pre = "";

            for (int x = 0; x < level; x++)
                pre += "    ";
            
            foreach (IEdge e in v)
            {
                file.Append("\r\n" + pre + e.Meta + " : " + e.To);

                if(!VertexOperations.IsLink(e))
                    GraphDebug_reccurent(level + 1, e.To, file);
            }
        }
        
    }
}
