using m0.Foundation;
using m0.Graph;
using m0.Util;
using m0.ZeroTypes;
using System;
using System.Collections.Generic;
using System.Linq;

namespace m0.ZeroCode
{
    internal sealed partial class Text2GraphSessionFast
    {
        void ResetTextualChildrenOrder()
        {
            textualChildrenOrderByParent = new Dictionary<IVertex, List<IEdge>>();
        }

        void RememberTextualChildEdge(IVertex parent, IEdge edge)
        {
            if (parent == null || edge == null)
                return;

            if (textualChildrenOrderByParent == null)
                ResetTextualChildrenOrder();

            List<IEdge> edges;
            if (!textualChildrenOrderByParent.TryGetValue(parent, out edges))
            {
                edges = new List<IEdge>();
                textualChildrenOrderByParent.Add(parent, edges);
            }

            edges.Add(edge);
        }

        void ReplaceRememberedTextualChildEdge(IVertex parent, IEdge oldEdge, IEdge newEdge)
        {
            if (parent == null || oldEdge == null || newEdge == null || textualChildrenOrderByParent == null)
                return;

            List<IEdge> edges;
            if (!textualChildrenOrderByParent.TryGetValue(parent, out edges) || edges == null)
                return;

            for (int i = 0; i < edges.Count; i++)
                if (object.ReferenceEquals(edges[i], oldEdge))
                {
                    edges[i] = newEdge;
                    return;
                }
        }

        bool TryReorderOutgoingEdgesInPlace(IVertex parent, List<IEdge> desiredOrder)
        {
            if (parent.OutEdgesRaw is not ExtandableList<IEdge> extensibleOutEdges)
                return false;

            for (int targetIndex = 0; targetIndex < desiredOrder.Count; targetIndex++)
            {
                if (object.ReferenceEquals(
                        extensibleOutEdges[targetIndex],
                        desiredOrder[targetIndex]))
                    continue;

                int sourceIndex = -1;
                for (int i = targetIndex + 1; i < extensibleOutEdges.Count; i++)
                    if (object.ReferenceEquals(
                            extensibleOutEdges[i],
                            desiredOrder[targetIndex]))
                    {
                        sourceIndex = i;
                        break;
                    }

                if (sourceIndex < 0)
                    return false;

                extensibleOutEdges.MoveItemWithoutCallbacks(sourceIndex, targetIndex);
                if (Metrics != null) Metrics.ReorderedEdges++;
            }

            return true;
        }

        bool TryTakeEdgeByReference(List<IEdge> edges, IEdge edge, out IEdge matched)
        {
            for (int i = 0; i < edges.Count; i++)
                if (object.ReferenceEquals(edges[i], edge))
                {
                    matched = edges[i];
                    edges.RemoveAt(i);
                    return true;
                }

            matched = null;
            return false;
        }

        static bool HasSameEdgeReferencesInTheSameOrder(IList<IEdge> left, IList<IEdge> right)
        {
            if (left.Count != right.Count)
                return false;

            for (int i = 0; i < left.Count; i++)
                if (!object.ReferenceEquals(left[i], right[i]))
                    return false;

            return true;
        }

        void RestoreOutgoingEdgesToTextualOrder(IVertex onlyParent = null)
        {
            if (textualChildrenOrderByParent == null || textualChildrenOrderByParent.Count == 0)
                return;

            if (onlyParent != null)
            {
                List<IEdge> remembered;
                if (textualChildrenOrderByParent.TryGetValue(onlyParent, out remembered) &&
                    remembered != null)
                    RestoreOutgoingEdgesToTextualOrderForParent(onlyParent, remembered);
                return;
            }

            // Snapshot keys: a recreate may replace the remembered list for a parent.
            List<KeyValuePair<IVertex, List<IEdge>>> parentsInTextualOrder =
                textualChildrenOrderByParent.ToList();

            foreach (KeyValuePair<IVertex, List<IEdge>> pair in parentsInTextualOrder)
                if (pair.Value != null)
                    RestoreOutgoingEdgesToTextualOrderForParent(pair.Key, pair.Value);
        }

        void RestoreOutgoingEdgesToTextualOrderForParent(IVertex parent, List<IEdge> rememberedEdges)
        {
            if (HasSameEdgeReferencesInTheSameOrder(parent.OutEdgesRaw, rememberedEdges))
                return;

            List<IEdge> currentEdges = parent.OutEdgesRaw.ToList();

            if (currentEdges.Count < 2)
                return;

            List<IEdge> remainingEdges = currentEdges.ToList();
            List<IEdge> reorderedEdges = new List<IEdge>(rememberedEdges.Count);

            foreach (IEdge edge in rememberedEdges)
            {
                IEdge matchedEdge;

                if (TryTakeEdgeByReference(remainingEdges, edge, out matchedEdge))
                    reorderedEdges.Add(matchedEdge);
            }

            reorderedEdges.AddRange(remainingEdges);

            if (HasSameEdgeReferencesInTheSameOrder(currentEdges, reorderedEdges))
                return;

            if (reorderedEdges.Count != currentEdges.Count)
                return;

            // Same edge objects, wrong order: permute in place instead of delete/add.
            if (remainingEdges.Count == 0 &&
                TryReorderOutgoingEdgesInPlace(parent, reorderedEdges))
                return;

            int firstMismatchIndex = 0;
            while (firstMismatchIndex < currentEdges.Count &&
                object.ReferenceEquals(
                    currentEdges[firstMismatchIndex],
                    reorderedEdges[firstMismatchIndex]))
                firstMismatchIndex++;

            List<IEdge> preservedPrefix = currentEdges.GetRange(
                0,
                firstMismatchIndex);
            List<IEdge> suffixToRecreate = reorderedEdges.GetRange(
                firstMismatchIndex,
                reorderedEdges.Count - firstMismatchIndex);
            List<IEdge> suffixToDelete = currentEdges.GetRange(
                firstMismatchIndex,
                currentEdges.Count - firstMismatchIndex);
            List<IEdge> recreatedSuffix = new List<IEdge>(suffixToRecreate.Count);
            Dictionary<IEdge, IEdge> recreatedEdgeByOriginal =
                new Dictionary<IEdge, IEdge>(suffixToRecreate.Count);

            if (Metrics != null) Metrics.ReorderedEdges += suffixToRecreate.Count;
            foreach (IEdge edge in suffixToRecreate)
            {
                IEdge recreatedEdge = parent.AddEdge(edge.Meta, edge.To);
                recreatedSuffix.Add(recreatedEdge);
                recreatedEdgeByOriginal.Add(edge, recreatedEdge);
            }

            foreach (IEdge edge in suffixToDelete)
                parent.DeleteEdge(edge);

            UpdateDeferredVertexLinkEdges(
                parent,
                recreatedEdgeByOriginal);

            List<IEdge> restoredEdges = preservedPrefix;
            restoredEdges.AddRange(recreatedSuffix);
            textualChildrenOrderByParent[parent] = restoredEdges;
        }

        HashSet<IVertex> SubGraphPreProcessing;

        // Association vertices reached by one link hop from the pre-parse subgraph.
        // Input and Output sit on an Association edge, which IsLink treats as a link.
        HashSet<IVertex> oldLinkTargetVertices;

        HashSet<IVertex> newParsedGraphVertices;

        bool newParsedGraphVerticesReady;

        IVertex parseRoot;

        void IndexPreviousGraph()
        {
            SubGraphPreProcessing = new HashSet<IVertex>(
                GraphUtil.GetSubGraphWithoutLinksAsList(baseVertex), ReferenceEqualityComparer.Instance);
            oldLinkTargetVertices = CollectOneHopLinkTargets(SubGraphPreProcessing);
            newParsedGraphVertices = null;
            newParsedGraphVerticesReady = false;
        }

        // One hop only. Walking onward through $EdgeTarget or $Is would pull in the library.
        static HashSet<IVertex> CollectOneHopLinkTargets(IEnumerable<IVertex> subgraphVertices)
        {
            HashSet<IVertex> linkTargets = new HashSet<IVertex>();

            if (subgraphVertices == null)
                return linkTargets;

            foreach (IVertex vertex in subgraphVertices)
            {
                if (vertex == null || vertex.OutEdgesRaw == null)
                    continue;

                foreach (IEdge edge in vertex.OutEdgesRaw)
                {
                    if (edge == null || edge.To == null)
                        continue;

                    if (!VertexOperations.IsLink(edge))
                        continue;

                    linkTargets.Add(edge.To);
                }
            }

            return linkTargets;
        }

        HashSet<IVertex> CollectParsedGraphVertices(IVertex parsedContent)
        {
            HashSet<IVertex> vertices = new HashSet<IVertex>();

            if (parsedContent == null)
                return vertices;

            IEnumerable<IVertex> withoutLinks =
                GraphUtil.GetSubGraphWithoutLinksAsList(parsedContent);

            if (withoutLinks != null)
            {
                foreach (IVertex vertex in withoutLinks)
                    if (vertex != null)
                        vertices.Add(vertex);
            }

            List<IVertex> subgraphVertices = vertices.ToList();

            foreach (IVertex vertex in subgraphVertices)
            {
                if (vertex.OutEdgesRaw == null)
                    continue;

                foreach (IEdge edge in vertex.OutEdgesRaw)
                {
                    if (edge == null || edge.To == null)
                        continue;

                    if (!VertexOperations.IsLink(edge))
                        continue;

                    vertices.Add(edge.To);
                }
            }

            return vertices;
        }

        void RememberNewParsedGraphVertices()
        {
            IVertex parsedContent = null;

            if (parseRoot != null)
            {
                IEdge firstParsedEdge = parseRoot.FirstOrDefault();

                if (firstParsedEdge != null)
                    parsedContent = firstParsedEdge.To;
            }

            newParsedGraphVertices = CollectParsedGraphVertices(parsedContent);
            newParsedGraphVerticesReady = true;
        }

        bool IsVertexInNewParsedGraph(IVertex vertex)
        {
            if (!newParsedGraphVerticesReady || vertex == null || newParsedGraphVertices == null)
                return false;

            return newParsedGraphVertices.Contains(vertex);
        }

        // Local association copy. Shared library vertices are in the new graph too.
        bool IsLocalOldLinkTarget(IVertex vertex)
        {
            if (vertex == null || oldLinkTargetVertices == null)
                return false;

            if (!oldLinkTargetVertices.Contains(vertex))
                return false;

            return !IsVertexInNewParsedGraph(vertex);
        }

        int CountSimilarEdges(IVertex findHere, IEdge toFind)
        {
            if (findHere == null || toFind == null || findHere.OutEdgesRaw == null)
                return 0;

            int count = 0;

            foreach (IEdge edge in findHere.OutEdgesRaw)
            {
                if (edge != null
                    && GeneralUtil.CompareStrings(edge.Meta, toFind.Meta)
                    && GeneralUtil.CompareStrings(edge.To, toFind.To))
                    count++;
            }

            return count;
        }

        static bool OutgoingEdgeMatchesMetaAndTo(IEnumerable<IEdge> edges, IEdge reference)
        {
            if (edges == null || reference == null)
                return false;

            foreach (IEdge edge in edges)
                if (edge != null
                    && edge.Meta == reference.Meta
                    && edge.To == reference.To)
                    return true;

            return false;
        }

        // $Empty, bootstrap and always-present vertices are shared. A same-valued
        // copy created while parsing must not inherit their external edges.
        HashSet<IVertex> SharedVerticesLeftInPlace()
        {
            HashSet<IVertex> sharedVertices = new HashSet<IVertex>();
            IVertex empty = MinusZero.Instance.Empty;

            if (empty != null)
                sharedVertices.Add(empty);

            IEnumerable<IVertex> bootstrapVertexes =
                MinusZero.Instance.BootstrapVertexes;

            if (bootstrapVertexes == null)
                return sharedVertices;

            foreach (IVertex bootstrapVertex in bootstrapVertexes)
                if (bootstrapVertex != null)
                    sharedVertices.Add(bootstrapVertex);

            return sharedVertices;
        }

        static bool IsSharedVertexLeftInPlace(
            IVertex vertex,
            HashSet<IVertex> sharedVertices)
        {
            if (vertex == null)
                return false;

            if (sharedVertices != null && sharedVertices.Contains(vertex))
                return true;

            return vertex.Store != null && vertex.Store.AlwaysPresent;
        }

        // Bootstrap metas such as Base.Vertex.$EdgeTarget are shared with the rest
        // of the platform, but a reparse of Base replaces them. External edges
        // must then move to the newly parsed equivalents.
        bool ShouldLeaveSharedVertexInPlaceDuringReparse(
            IVertex vertex,
            HashSet<IVertex> sharedVertices)
        {
            if (vertex == null)
                return false;

            if (object.ReferenceEquals(vertex, MinusZero.Instance.Empty))
                return true;

            if (vertex.Store != null && vertex.Store.AlwaysPresent)
                return true;

            if (!IsSharedVertexLeftInPlace(vertex, sharedVertices))
                return false;

            return SubGraphPreProcessing == null || !SubGraphPreProcessing.Contains(vertex);
        }

        // Reparse keeps the old subgraph attached until replacement. Imports then
        // bind metas such as $EdgeTarget to those old vertices. Map them onto the
        // newly parsed equivalents before the old subgraph is deleted.
        void RetargetSelfMetaLinksInNewGraph()
        {
            if (SubGraphPreProcessing == null || SubGraphPreProcessing.Count <= 1 || parseRoot == null)
                return;

            IEdge fileRootEdge = parseRoot.FirstOrDefault();
            if (fileRootEdge?.To == null)
                return;

            var mapped = new Dictionary<IVertex, IVertex>(ReferenceEqualityComparer.Instance);
            MapOldVertexToNewVertex(baseVertex, fileRootEdge.To, mapped);

            if (mapped.Count == 0)
                return;

            var pending = new Stack<IVertex>();
            var seen = new HashSet<IVertex>(ReferenceEqualityComparer.Instance);
            pending.Push(parseRoot);

            while (pending.Count > 0)
            {
                IVertex current = pending.Pop();
                if (current == null || !seen.Add(current) || current.OutEdgesRaw == null)
                    continue;

                foreach (IEdge outgoing in current.OutEdgesRaw.ToList())
                {
                    IEdge edge = outgoing;
                    if (edge == null)
                        continue;

                    IVertex newMeta = MappedSelfMetaVertex(edge.Meta, mapped);
                    IVertex newTo = MappedSelfMetaVertex(edge.To, mapped);

                    if (!object.ReferenceEquals(newMeta, edge.Meta) ||
                        !object.ReferenceEquals(newTo, edge.To))
                    {
                        IEdge replaced = ReplaceOutgoingEdgePreservingIndex(edge, newMeta, newTo);
                        if (replaced != null)
                        {
                            ReplaceRememberedTextualChildEdge(edge.From, edge, replaced);
                            var recreated = new Dictionary<IEdge, IEdge> { { edge, replaced } };
                            UpdateDeferredVertexLinkEdges(edge.From, recreated);
                            edge = replaced;
                        }
                    }

                    if (edge.To != null && !VertexOperations.IsLink_OldVersion(edge))
                        pending.Push(edge.To);
                }
            }

        }

        bool IsVertexOwnedFromOutsideParseSubgraph(IVertex vertex)
        {
            if (vertex == null || vertex.InEdgesRaw == null || SubGraphPreProcessing == null)
                return false;

            foreach (IEdge inEdge in vertex.InEdgesRaw)
            {
                if (inEdge?.From == null || VertexOperations.IsLink_OldVersion(inEdge))
                    continue;

                if (!SubGraphPreProcessing.Contains(inEdge.From))
                    return true;
            }

            return false;
        }

        IVertex MappedSelfMetaVertex(
            IVertex vertex,
            Dictionary<IVertex, IVertex> mapped)
        {
            if (vertex == null || ShouldLeaveSelfMetaVertexInPlace(vertex))
                return vertex;

            IVertex mappedVertex;
            return mapped.TryGetValue(vertex, out mappedVertex) ? mappedVertex : vertex;
        }

        // Bootstrap includes System\Meta\Base and ZeroUML. Those vertices are
        // shared with the rest of the platform, but a reparse of that same
        // subgraph still has to replace them. Only $Empty and AlwaysPresent
        // stay in place.
        static bool ShouldLeaveSelfMetaVertexInPlace(IVertex vertex)
        {
            if (vertex == null)
                return false;

            if (object.ReferenceEquals(vertex, MinusZero.Instance.Empty))
                return true;

            return vertex.Store != null && vertex.Store.AlwaysPresent;
        }

        void MapOldVertexToNewVertex(
            IVertex oldVertex,
            IVertex newVertex,
            Dictionary<IVertex, IVertex> mapped)
        {
            if (oldVertex == null || newVertex == null)
                return;

            if (ShouldLeaveSelfMetaVertexInPlace(oldVertex))
                return;

            if (mapped.ContainsKey(oldVertex))
                return;

            mapped.Add(oldVertex, newVertex);

            List<IEdge> oldChildren = SelfMetaContainmentEdges(oldVertex);
            List<IEdge> newChildren = SelfMetaContainmentEdges(newVertex);
            bool[] used = new bool[newChildren.Count];

            foreach (IEdge oldEdge in oldChildren)
            {
                for (int i = 0; i < newChildren.Count; i++)
                {
                    if (used[i] || !SelfMetaEdgesMatchByValue(oldEdge, newChildren[i]))
                        continue;

                    used[i] = true;
                    MapOldVertexToNewVertex(
                        oldEdge.To,
                        newChildren[i].To,
                        mapped);
                    break;
                }
            }
        }

        List<IEdge> SelfMetaContainmentEdges(IVertex vertex)
        {
            var edges = new List<IEdge>();
            if (vertex?.OutEdgesRaw == null)
                return edges;

            foreach (IEdge edge in vertex.OutEdgesRaw)
            {
                if (edge?.To == null || edge.To is ToVertexMock)
                    continue;

                if (object.ReferenceEquals(vertex, baseVertex) &&
                    (GeneralUtil.CompareStrings(edge.Meta, "$ParseRoot") ||
                     GeneralUtil.CompareStrings(edge.Meta, "$ParseArtefacts") ||
                     GeneralUtil.CompareStrings(edge.To, "$ParseRoot") ||
                     GeneralUtil.CompareStrings(edge.To, "$ParseArtefacts")))
                    continue;

                if (!VertexOperations.IsLink_OldVersion(edge))
                    edges.Add(edge);
            }

            return edges;
        }

        static bool SelfMetaEdgesMatchByValue(IEdge left, IEdge right)
        {
            return left != null &&
                right != null &&
                GeneralUtil.CompareStrings(left.Meta, right.Meta) &&
                GeneralUtil.CompareStrings(left.To, right.To);
        }

        void MoveInEdgesComingFromOutsideOfSubGraphToParseRoot()
        {
            // A fresh destination has only the temporary $ParseRoot. No old
            // targets can need retargeting, regardless of the new graph size.
            if (baseVertex.OutEdgesRaw.Count == 1 && baseVertex.OutEdgesRaw[0].To == parseRoot)
                return;
            if (oldLinkTargetVertices.Count != 0)
                RememberNewParsedGraphVertices();

            var visited = new HashSet<IVertex>(ReferenceEqualityComparer.Instance);
            HashSet<IVertex> sharedVertices = SharedVerticesLeftInPlace();

            MoveInEdgesComingFromOutsideOfSubGraphToParseRoot_Reccurent(
                baseVertex,
                parseRoot.FirstOrDefault().To,
                visited,
                sharedVertices);
        }

        void MoveInEdgesComingFromOutsideOfSubGraphToParseRoot_Reccurent(
            IVertex iterationRoot,
            IVertex parsedVertex,
            HashSet<IVertex> visited,
            HashSet<IVertex> sharedVertices)
        {
            IList<IEdge> OutEdgesRaw = iterationRoot.OutEdgesRaw.ToList();

            foreach (IEdge e in OutEdgesRaw)
            {
                if (e.To == parseRoot || visited.Contains(e.To))
                    continue;

                if (VertexOperations.IsLink(e))
                {
                    if (IsLocalOldLinkTarget(e.To))
                        RetargetUniqueLinkInstanceMetas(e, parsedVertex);

                    continue;
                }

                visited.Add(e.To);

                IEdge foundInParsed = FindSimilarEdge(parsedVertex, e);

                if (foundInParsed == null || foundInParsed.To == e.To)
                    continue;

                if (ShouldLeaveSharedVertexInPlaceDuringReparse(e.To, sharedVertices))
                    continue;

                MoveInEdgesComingFromOutsideOfSubGraphToParseVertex_forOneVertex(e.To, foundInParsed.To);

                MoveInEdgesComingFromOutsideOfSubGraphToParseRoot_Reccurent(
                    e.To,
                    foundInParsed.To,
                    visited,
                    sharedVertices);
            }
        }

        static IVertex EdgeVertexSlot(IVertex edgeVertex, IVertex slotMeta)
        {
            if (edgeVertex == null || slotMeta == null || edgeVertex.OutEdgesRaw == null)
                return null;

            foreach (IEdge slotEdge in edgeVertex.OutEdgesRaw)
                if (slotEdge != null && object.ReferenceEquals(slotEdge.Meta, slotMeta))
                    return slotEdge.To;

            return null;
        }

        void RetargetEdgeVertexMetaSlot(
            IVertex oldAssociation,
            IVertex newAssociation,
            IVertex instanceFrom,
            IVertex instanceTo)
        {
            IVertex fromSlot = m0.ZeroTypes.Edge.From_meta;
            IVertex metaSlot = m0.ZeroTypes.Edge.Meta_meta;
            IVertex toSlot = m0.ZeroTypes.Edge.To_meta;

            if (fromSlot == null
                || metaSlot == null
                || toSlot == null
                || oldAssociation == null
                || oldAssociation.InEdgesRaw == null)
                return;

            foreach (IEdge metaSlotEdge in oldAssociation.InEdgesRaw.ToList())
            {
                if (metaSlotEdge == null || metaSlotEdge.From == null)
                    continue;

                if (!object.ReferenceEquals(metaSlotEdge.Meta, metaSlot))
                    continue;

                if (!object.ReferenceEquals(EdgeVertexSlot(metaSlotEdge.From, fromSlot), instanceFrom))
                    continue;

                if (!object.ReferenceEquals(EdgeVertexSlot(metaSlotEdge.From, toSlot), instanceTo))
                    continue;

                RetargetOutgoingEdgePreservingIndex(
                    metaSlotEdge,
                    metaSlot,
                    newAssociation);
            }
        }

        // Unique link pair only. Does not walk children and does not move other in-edges.
        void RetargetUniqueLinkInstanceMetas(IEdge linkEdge, IVertex parsedParent)
        {
            try
            {
                if (linkEdge == null || linkEdge.To == null || parsedParent == null)
                    return;

                if (CountSimilarEdges(parsedParent, linkEdge) != 1)
                    return;

                IEdge found = FindSimilarEdge(parsedParent, linkEdge);

                if (found == null
                    || found.To == null
                    || object.ReferenceEquals(found.To, linkEdge.To))
                    return;

                IVertex oldAssociation = linkEdge.To;
                IVertex newAssociation = found.To;

                if (oldAssociation.MetaInEdgesRaw == null || SubGraphPreProcessing == null)
                    return;

                foreach (IEdge metaInEdge in oldAssociation.MetaInEdgesRaw.ToList())
                {
                    if (metaInEdge == null || metaInEdge.From == null)
                        continue;

                    if (SubGraphPreProcessing.Contains(metaInEdge.From))
                        continue;

                    bool matchedOutEdges = false;

                    try
                    {
                        matchedOutEdges = OutgoingEdgeMatchesMetaAndTo(
                            metaInEdge.From.ToList(),
                            metaInEdge);
                    }
                    catch
                    {
                    }

                    if (!matchedOutEdges)
                        continue;

                    bool retargeted = false;

                    foreach (IEdge outgoingEdge in metaInEdge.From.ToList())
                        if (outgoingEdge.Meta == metaInEdge.Meta && outgoingEdge.To == metaInEdge.To)
                        {
                            OutgoingEdgeRetargetResult result =
                                RetargetOutgoingEdgePreservingIndex(
                                    outgoingEdge,
                                    newAssociation,
                                    outgoingEdge.To);

                            if (result == OutgoingEdgeRetargetResult.Retargeted)
                                retargeted = true;
                        }

                    if (retargeted)
                        RetargetEdgeVertexMetaSlot(
                            oldAssociation,
                            newAssociation,
                            metaInEdge.From,
                            metaInEdge.To);
                }
            }
            catch
            {
            }
        }

        IEdge FindSimilarEdge(IVertex findHere, IEdge toFind)
        {
            List<IEdge> matches = findHere.OutEdgesRaw
                .Where(e => e != null
                    && GeneralUtil.CompareStrings(e.Meta, toFind.Meta)
                    && GeneralUtil.CompareStrings(e.To, toFind.To))
                .ToList();

            IEdge found = null;

            if (matches.Count > 0)
            {
                int sourceOccurrence = GetMatchingEdgeOccurrence(toFind.From, toFind);

                if (sourceOccurrence > 0 && sourceOccurrence <= matches.Count)
                    found = matches[sourceOccurrence - 1];
                else
                    found = matches[0];
            }

            return found;
        }

        static int OutgoingEdgeIndex(IVertex from, IEdge edge)
        {
            if (from == null || edge == null || from.OutEdgesRaw == null)
                return -1;

            IList<IEdge> edges = from.OutEdgesRaw;

            for (int index = 0; index < edges.Count; index++)
                if (object.ReferenceEquals(edges[index], edge))
                    return index;

            return -1;
        }

        enum OutgoingEdgeRetargetResult
        {
            Skipped,
            Retargeted,
            DeleteDidNotRemoveEdge
        }

        // Delete then Add appends the edge. Move it back so siblings keep their order.
        static OutgoingEdgeRetargetResult RetargetOutgoingEdgePreservingIndex(
            IEdge edge,
            IVertex meta,
            IVertex to)
        {
            ReplaceOutgoingEdgePreservingIndex(edge, meta, to, out OutgoingEdgeRetargetResult result);
            return result;
        }

        static IEdge ReplaceOutgoingEdgePreservingIndex(
            IEdge edge,
            IVertex meta,
            IVertex to)
        {
            return ReplaceOutgoingEdgePreservingIndex(edge, meta, to, out _);
        }

        static IEdge ReplaceOutgoingEdgePreservingIndex(
            IEdge edge,
            IVertex meta,
            IVertex to,
            out OutgoingEdgeRetargetResult result)
        {
            result = OutgoingEdgeRetargetResult.Skipped;

            if (edge == null || edge.From == null)
                return null;

            IVertex from = edge.From;
            IList<IEdge> outEdges = from.OutEdgesRaw;

            if (outEdges == null)
                return null;

            int index = OutgoingEdgeIndex(from, edge);
            int countBeforeDelete = outEdges.Count;

            from.DeleteEdge(edge);

            if (outEdges.Count == countBeforeDelete)
            {
                result = OutgoingEdgeRetargetResult.DeleteDidNotRemoveEdge;
                return null;
            }

            IEdge replaced = from.AddEdge(meta, to);
            int lastIndex = outEdges.Count - 1;

            if (index >= 0 &&
                index < lastIndex &&
                outEdges is ExtandableList<IEdge> extensibleOutEdges)
                extensibleOutEdges.MoveItemWithoutCallbacks(lastIndex, index);

            result = OutgoingEdgeRetargetResult.Retargeted;
            return replaced;
        }

        void MoveInEdgesComingFromOutsideOfSubGraphToParseVertex_forOneVertex(IVertex existing, IVertex parsedVertex)
        {
            IList<IEdge> InEdgesRaw = existing.InEdgesRaw.ToList();

            foreach (IEdge e in InEdgesRaw)
                if (!SubGraphPreProcessing.Contains(e.From))
                    RetargetOutgoingEdgePreservingIndex(e, e.Meta, parsedVertex);

            IList<IEdge> MetaInEdgesRaw = existing.MetaInEdgesRaw.ToList();

            foreach (IEdge e in MetaInEdgesRaw)
                if (!SubGraphPreProcessing.Contains(e.From))
                {
                    foreach (IEdge outgoingEdge in e.From.ToList())
                        if (outgoingEdge.Meta == e.Meta && outgoingEdge.To == e.To)
                            RetargetOutgoingEdgePreservingIndex(
                                outgoingEdge,
                                parsedVertex,
                                outgoingEdge.To);
                }
        }

        void MoveTriggersToParseRoot()
        {
            IVertex System = GraphUtil.GetQueryOutFirst(MinusZero.Instance.Root, null, "System");
            IVertex Meta = GraphUtil.GetQueryOutFirst(System, null, "Meta");
            IVertex Base = GraphUtil.GetQueryOutFirst(Meta, null, "Base");
            IVertex Vertex = GraphUtil.GetQueryOutFirst(Base, null, "Vertex");
            IVertex GraphChangeTriggerDollar = GraphUtil.GetQueryOutFirst(Vertex, null, "$GraphChangeTrigger");

            foreach (IEdge e in GraphUtil.GetQueryOut(baseVertex, "$GraphChangeTrigger", null))
            {
                IVertex newGraphChangeTrigger = parseRoot.OutEdges[0].To.AddVertex(GraphChangeTriggerDollar, e.To.Value);

                foreach (IEdge ee in e.To)
                    newGraphChangeTrigger.AddEdge(ee.Meta, ee.To);

                e.From.DeleteEdge(e);
            }
        }

        void AddError(int lineNumber, string value)
        {
            IVertex System = GraphUtil.GetQueryOutFirst(MinusZero.Instance.Root, null, "System");
            IVertex Meta = GraphUtil.GetQueryOutFirst(System, null, "Meta");
            IVertex smz = GraphUtil.GetQueryOutFirst(Meta, null, "ZeroTypes");

            IVertex Exception = GraphUtil.GetQueryOutFirst(smz, null, "Exception");

            IVertex error = VertexOperations.AddInstance(errorList, Exception);

            error.AddVertex(GraphUtil.GetQueryOutFirst(Exception, null, "Where"), lineNumber.ToString());

            IVertex ExceptionLevelEnum = GraphUtil.GetQueryOutFirst(smz, null, "ExceptionLevelEnum");

            error.AddEdge(GraphUtil.GetQueryOutFirst(Exception, null, "Type"), GraphUtil.GetQueryOutFirst(ExceptionLevelEnum, null, "Error"));

            GraphUtil.SetVertexValue(error, GraphUtil.GetQueryOutFirst(Exception, null, "What"), value);
        }

        void DeleteAllEdgesFromBaseVertex()
        {
            List<List<IEdge>> toDelete = new List<List<IEdge>>();

            foreach (IEdge e in baseVertex.ToList())
                if (!GeneralUtil.CompareStrings(e.Meta, "$ParseRoot") && !GeneralUtil.CompareStrings(e.Meta, "$GraphChangeTrigger"))
                    toDelete.Add(GraphUtil.GetSubGraphAsEdgesWithoutLinksAsList(e));

            foreach (List<IEdge> edgesList in toDelete)
                foreach (IEdge e in edgesList)
                    if (e?.From != null &&
                        (object.ReferenceEquals(e.From, baseVertex) ||
                         !IsVertexOwnedFromOutsideParseSubgraph(e.From)))
                        e.From.DeleteEdge(e);
        }

        void MoveAllParseRootEdgesToBaseVertex()
        {
            if (parseRoot.OutEdges.Count == 0)
                return;

            IVertex source = parseRoot.First().To;
            object firstValue = source.Value;
            var moved = new Dictionary<IEdge, IEdge>(ReferenceEqualityComparer.Instance);

            foreach (IEdge e in source.OutEdgesRaw.ToList())
            {
                moved[e] = baseVertex.AddEdge(e.Meta, e.To);
                e.From.DeleteEdge(e);
            }

            TransferRootLinks(source, baseVertex, moved);
            GraphUtil.DeleteEdgeByMeta(baseVertex, "$ParseRoot");

            baseVertex.Value = firstValue;
        }

        void MoveInEdgesFromOneVertexToAnother(IEdge fromEdge, IEdge toEdge)
        {
            IVertex fromVertex = fromEdge.To;
            IVertex toVertex = toEdge.To;

            IList<IEdge> InEdgesRaw = fromVertex.InEdgesRaw.ToList();

            foreach (IEdge e in InEdgesRaw)
            {
                if (e.From == fromEdge.From && e.Meta == fromEdge.Meta)
                    e.From.AddEdge(toEdge.Meta, toVertex);
                else
                    e.From.AddEdge(e.Meta, toVertex);

                e.From.DeleteEdge(e);
            }

            IList<IEdge> MetaInEdgesRaw = fromVertex.MetaInEdgesRaw.ToList();

            foreach (IEdge e in MetaInEdgesRaw)
            {
                foreach (IEdge ee in e.From.ToList())
                    if (ee.Meta == e.Meta && ee.To == e.To)
                    {
                        e.From.AddEdge(toVertex, e.To);
                        e.From.DeleteEdge(ee);
                    }
            }
        }
    }
}
