using m0.Foundation;
using m0.Graph;
using m0.Util;
using m0.ZeroCode.Helpers;
using m0.ZeroTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace m0.ZeroCode
{
    sealed class LinkWriterFast
    {
        IVertex Vertex;

        Graph2TextProcessingFast processor;

        readonly HashSet<IVertex> linkBeenList = new(ReferenceEqualityComparer.Instance);
        readonly Dictionary<IVertex, int> shortestPathToVertex = new(ReferenceEqualityComparer.Instance);
        readonly List<IEdge> path = new();

        internal void Reset()
        {
            Vertex = null;
            linkBeenList.Clear();
            shortestPathToVertex.Clear();
            path.Clear();
        }

        string shortestLink;
        int shortestLinkLength;

        FormalTextLanguageDictinaries dict;

        static bool TryGetParentIsContextualShortcut(
            IVertex vertex,
            IEdge parent,
            out string shortcut,
            out int matchingContextCount)
        {
            shortcut = null;
            matchingContextCount = 0;

            if (vertex?.Value == null || parent?.To == null)
                return false;

            foreach (IEdge isEdge in GraphUtil.GetQueryOut(parent.To, "$Is", null))
            {
                IVertex typeVertex = isEdge.To;

                if (ReferenceEquals(typeVertex, vertex))
                {
                    matchingContextCount++;
                    shortcut = vertex.Value.ToString();
                    continue;
                }

                foreach (IEdge childEdge in
                    GraphUtil.GetQueryOut(typeVertex, null, vertex.Value))
                    if (ReferenceEquals(childEdge.To, vertex))
                    {
                        matchingContextCount++;
                        shortcut = vertex.Value.ToString();
                        break;
                    }
            }

            return matchingContextCount == 1;
        }

        public string Process(FormalTextLanguageDictinaries language, Graph2TextProcessingFast generator, IVertex v, IEdge context)
        {
            dict = language;

            processor = generator;

            Vertex = v;

            if (context != null)
            {
                string contextualShortcut;
                int matchingContextCount;
                bool hasContextualShortcut =
                    TryGetParentIsContextualShortcut(
                        v,
                        context,
                        out contextualShortcut,
                        out matchingContextCount);

                if (hasContextualShortcut)
                {
                    return (v.Value.ToString());
                }
            }

            if (context != null)
            {
                bool childShortcutMatches = false;

                if (v?.Value != null && processor.EffectiveMeta(context) != null)
                    foreach (IEdge e in
                        GraphUtil.GetQueryOut(
                            processor.EffectiveMeta(context),
                            null,
                            v.Value))
                        if (v == e.To)
                        {
                            childShortcutMatches = true;
                            break;
                        }

                if (childShortcutMatches)
                {
                    return (v.Value.ToString());
                }
            }

            if (processor.VerticesDictionary.TryGetValue(
                v,
                out VertexDataFast cachedVertex))
                return cachedVertex.LinkString;

            shortestPathToVertex.Clear();

            shortestLink = "LINK NOT FOUND";
            shortestLinkLength = int.MaxValue;
            SearchLinks(v, path);
            if (shortestLinkLength == int.MaxValue &&
                processor.SubGraphVerticesDictionary.TryGetValue(
                    v,
                    out VertexDataFast subGraphVertex))
            {
                return processor.LocalAddress(subGraphVertex);
            }

            processor.VerticesDictionary.Add(v, new VertexDataFast(shortestLink, shortestLinkLength));
            return shortestLink;
        }

        static void Append(FormalTextLanguageDictinaries dict, StringBuilder s, IVertex v)
        {
            if (v == null || v.Value == null)
                return;

            if (GeneralUtil.CompareStrings(v.Value, ""))
                return;

            s.Append(ZeroCodeCommon.stringToPossiblyEscapedString(dict, v.Value.ToString()));
        }

        public static string GetStringFromEdgesList(FormalTextLanguageDictinaries dict, List<IEdge> edgesList, bool isImportMeta, bool isRelativeToImport = false)
        {
            var s = new StringBuilder();
            for (int x = edgesList.Count - 1; x != -1; x--)
            {
                IEdge e = edgesList[x];
                if (x != edgesList.Count - 1)
                    s.Append(dict.QuerySlash);
                if (e.To == null)
                {
                    Append(dict, s, e.Meta);
                    continue;
                }
                bool force = GraphUtil.HasForceMetaInLinkMarker(e.Meta);
                if (force && GraphUtil.IsMetaOnlyEnoughToIdentifyEdge(e))
                {
                    Append(dict, s, e.Meta);
                    s.Append(dict.MetaSeparator);
                    continue;
                }

                bool metaIsNullOrEmpty = Graph2TextProcessingFast.IsNullOrEmpty(e.Meta);
                bool toVertexEnough = VertexOperations.IsToVertexEnoughToIdentifyEdge(e.From, e.To);
                bool toValueIsEmpty =
                    e.To.Value == null ||
                    GeneralUtil.CompareStrings(e.To.Value, "");
                // Empty To cannot appear in the link. Keep meta, including $Empty,
                // so the segment is $Empty: rather than a trailing slash.
                bool includeMeta = toValueIsEmpty ||
                    (!metaIsNullOrEmpty &&
                    (force || !toVertexEnough));
                // Ordinary imports use a leading ':' to select by value, unlike meta imports.
                // Empty To still needs the trailing meta separator, so keep Meta: form.
                bool leadingSeparator = isRelativeToImport && !isImportMeta &&
                    !toValueIsEmpty &&
                    (!includeMeta || (!force && !Graph2TextProcessingFast.IsNullOrEmpty(e.To)));
                if (leadingSeparator)
                    s.Append(dict.MetaSeparator);
                if (includeMeta)
                {
                    Append(dict, s, e.Meta);
                    if (!leadingSeparator)
                        s.Append(dict.MetaSeparator);
                }
                Append(dict, s, e.To);

                var siblings = GraphUtil.GetQueryOutResult(e.From, e.Meta?.Value, e.To.Value);
                if (siblings.Count <= 1)
                    continue;
                int pos = 0;
                while (pos < siblings.Count && siblings[pos++].To != e.To) { }
                s.Append(dict.SetIndexPrefix).Append('"').Append(pos).Append('"').Append(dict.SetIndexPostfix);
            }
            return s.ToString();
        }

        void SearchLinks(IVertex v, List<IEdge> edgesList)
        {
            int currentPathLength = edgesList.Count;

            if (currentPathLength >= shortestLinkLength)
            {
                return;
            }

            if (shortestPathToVertex.TryGetValue(
                    v,
                    out int previousPathLength) &&
                previousPathLength < currentPathLength)
            {
                return;
            }

            shortestPathToVertex[v] = currentPathLength;

            if (v == MinusZero.Instance.Root)
            {
                string s = "";
                if (edgesList.Count > 0)
                    s = processor.KeepRootLinkUnambiguous(
                        GetStringFromEdgesList(dict, edgesList, false), Vertex);

                KeepBest(edgesList.Count, false, s);

                return;
            }

            if (processor.TryGetImports(v, out List<ImportScope.Binding> imports))
            {
                foreach (ImportScope.Binding import in imports)
                {
                    if (edgesList.Count == 0)
                        continue;

                    bool direct = ImportScope.IsDirect(import.ImportKind);
                    bool isMeta = ImportScope.IsMeta(import.ImportKind);
                    string candidate = GetStringFromEdgesList(dict, edgesList, isMeta, true);
                    if (!direct)
                        candidate = ZeroCodeCommon.stringToPossiblyEscapedString(dict, import.Alias)
                            + dict.QuerySlash + candidate;

                    if (processor.ImportLinkResolvesToTarget(candidate, Vertex) &&
                        KeepBest(edgesList.Count + (direct ? 0 : 1), isMeta, candidate))
                        return;
                }
            }

            linkBeenList.Add(v);

            foreach (IEdge e in v.InEdgesRaw)
            {
                if (e.From == null || processor.IsNext(e) || processor.IsLink(e))
                    continue;

                bool alreadyVisited = linkBeenList.Contains(e.From);

                if (!alreadyVisited)
                {
                    edgesList.Add(e);

                    SearchLinks(e.From, edgesList);

                    edgesList.RemoveAt(edgesList.Count - 1);
                }
            }

            linkBeenList.Remove(v);
        }

        private bool KeepBest(int candidateLength, bool _isMetaDirect, string returnedLink)
        {
            if (returnedLink != null)
            {
                bool canUse = true;
                string properVertexLink = "<not-in-subgraph>";
                string toTestLink = returnedLink;
                bool subGraphContainsVertex =
                    this.processor.SubGraphVerticesDictionary.ContainsKey(Vertex);

                if (subGraphContainsVertex)
                {
                    canUse = false;

                    properVertexLink = this.processor.SubGraphVerticesDictionary[Vertex].LinkString;

                    if (_isMetaDirect == false)
                    {
                        const string storeMarker = "$Store:\\";
                        int storeMarkerPosition = returnedLink.IndexOf(
                            storeMarker,
                            StringComparison.OrdinalIgnoreCase);

                        if (storeMarkerPosition != -1)
                        {
                            toTestLink = returnedLink.Substring(
                                storeMarkerPosition + storeMarker.Length);
                        }
                        else
                        {
                            int positionOfFirstSlash = returnedLink.IndexOf('\\');

                            if (positionOfFirstSlash != -1)
                                toTestLink = returnedLink.Substring(positionOfFirstSlash);
                        }
                    }

                    if (properVertexLink.EndsWith(toTestLink))
                        canUse = true;
                }

                bool isBestCandidate = candidateLength < shortestLinkLength && canUse;

                if (isBestCandidate)
                {
                    shortestLink = returnedLink;

                    shortestLinkLength = candidateLength;
                    return true;
                }
            }

            return false;
        }
    }

    sealed class RootLinkWriterFast
    {
        public string Process(FormalTextLanguageDictinaries language, Graph2TextProcessingFast generator, IVertex v)
        {
            IVertex root = MinusZero.Instance.Root;
            List<IEdge> shortestPath =
                GetEdgesBetweenVertexesSkippingLinks(v, root);

            if (shortestPath == null)
                shortestPath =
                    GraphUtil.GetEdgesBetweenVertexes_byInEdges(v, root);

            if (shortestPath == null)
                return "### LINK NOT FOUND ###";

            shortestPath.Reverse();

            return LinkWriterFast.GetStringFromEdgesList(
                language,
                shortestPath,
                true);
        }

        static List<IEdge> GetEdgesBetweenVertexesSkippingLinks(
            IVertex from,
            IVertex to)
        {
            if (from == null || to == null)
                return null;

            if (from == to)
                return new List<IEdge>();

            HashSet<IVertex> visited = new HashSet<IVertex>(ReferenceEqualityComparer.Instance);
            Dictionary<IVertex, IEdge> parentEdge =
                new Dictionary<IVertex, IEdge>();
            Queue<IVertex> queue = new Queue<IVertex>();

            visited.Add(from);
            parentEdge[from] = null;
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                IVertex current = queue.Dequeue();

                if (current == to)
                    break;

                foreach (IEdge edge in current.InEdgesRaw)
                {
                    if (edge == null ||
                        edge.From == null ||
                        (edge.Meta != null &&
                            VertexOperations.IsLink_OldVersion(edge)))
                        continue;

                    IVertex edgeFrom = edge.From;

                    if (visited.Contains(edgeFrom))
                        continue;

                    visited.Add(edgeFrom);
                    parentEdge[edgeFrom] = edge;
                    queue.Enqueue(edgeFrom);
                }
            }

            if (!parentEdge.ContainsKey(to))
                return null;

            List<IEdge> pathFromRootTowardVertex = new List<IEdge>();

            for (IEdge edge = parentEdge[to];
                edge != null;
                edge = parentEdge[edge.To])
                pathFromRootTowardVertex.Add(edge);

            return pathFromRootTowardVertex;
        }
    }

}
