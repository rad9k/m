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
    internal sealed partial class Graph2TextProcessingFast
    {
        public static bool PreserveFullIsLink = true;

        private readonly FormalTextLanguageDictionariesFast dict;
        private readonly Dictionary<string, Match[]> templates = new(StringComparer.Ordinal);
        private readonly Dictionary<IVertex, bool> linkMetas = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<IEdge, string> segments = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<IEdge, IVertex> nextOwners = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<IVertex> sequenceBlocks = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<IVertex> numberedBlocks = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<IEdge, string> numberedSegments = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<IVertex> hasNext = new(ReferenceEqualityComparer.Instance);
        private bool pathsIndexed;
        private readonly HashSet<IEdge> newLinesBeenList = new(ReferenceEqualityComparer.Instance);
        private Dictionary<IVertex, List<ImportScope.Binding>> importsByTarget;
        private Dictionary<string, List<VertexDataFast>> localNames;
        private bool linearFragment;

        public Graph2TextProcessingFast(IVertex formalTextLanguage)
        {
            dict = DictionariesForFormalTextLanguageFactoryFast.Get(formalTextLanguage);
            DoKeywordDefinitionContainLocalRoot_Dictionary = new Dictionary<IVertex, bool>(ReferenceEqualityComparer.Instance);
            DoKeywordDefinitionContainStartInLocalRoot_Dictionary = new Dictionary<IVertex, bool>(ReferenceEqualityComparer.Instance);
            keywordManyRootDictionary = new Dictionary<IVertex, KeywordManyRootFast>(ReferenceEqualityComparer.Instance);
            BeenList = new(ReferenceEqualityComparer.Instance);
            BeenList_Keyword = new(ReferenceEqualityComparer.Instance);
            newLineDescentVisitedEdges = new(ReferenceEqualityComparer.Instance);
            VerticesDictionary = new Dictionary<IVertex, VertexDataFast>(ReferenceEqualityComparer.Instance);
            SubGraphVerticesDictionary = new Dictionary<IVertex, VertexDataFast>(ReferenceEqualityComparer.Instance);
            KeywordMatchedSubGraphEdges = new Dictionary<IEdge, KeywordMatchFast>(ReferenceEqualityComparer.Instance);
            Source = new StringBuilder(4096);
        }

        public string Process(IEdge graphBaseEdge, CodeRepresentationEnum codeRepresentation)
        {
            if (graphBaseEdge?.To == null || !Enum.IsDefined(codeRepresentation))
                return null;
            try
            {
                BaseEdge = graphBaseEdge;
                shouldUseCurrentPathForFirstVertexAppend = codeRepresentation == CodeRepresentationEnum.VertexAndManyLines;
                linearFragment = codeRepresentation == CodeRepresentationEnum.LinearizedManyLines;
                omitFirstLineBreak = !shouldUseCurrentPathForFirstVertexAppend;
                pendingLines = tabTimes = 0;
                // In a flat sequence, declarations inside the first entry are nested,
                // so the parser will not read them as imports for the whole fragment.
                bool includeOriginImports = !linearFragment || !FragmentRoots().Skip(1).Any();
                importScope = ImportScope.Capture(dict, BaseEdge.To, includeOriginImports, restrictToLanguageMetas: true);

                if (shouldUseCurrentPathForFirstVertexAppend)
                {
                    SubGraphVerticesDictionary.Add(BaseEdge.To, new VertexDataFast("", 0));
                    BeenList.Add(BaseEdge);
                }

                // Absolute graph paths and printed block indentation are independent.
                // A fragment needs no synthetic graph parent or temporary START vertex.
                pathsIndexed = false;
                foreach (IEdge edge in Roots())
                    IndexPaths(edge, null, 0);
                pathsIndexed = true;
                BeenList.Clear();
                foreach (IEdge edge in Roots())
                    MatchKeywords(edge, null);
                BeenList.Clear();
                IndexImports();

                if (shouldUseCurrentPathForFirstVertexAppend)
                {
                    BeenList.Add(BaseEdge);
                    AppendAsNew(BaseEdge.To);
                }
                foreach (IEdge edge in Roots())
                    WriteEdge(edge, shouldUseCurrentPathForFirstVertexAppend ? 1 : 0,
                        shouldUseCurrentPathForFirstVertexAppend ? BaseEdge : null, null);

                string result = Source.ToString();
                if (!shouldUseCurrentPathForFirstVertexAppend && result.EndsWith("\r\n", StringComparison.Ordinal))
                    result = result[..^2];
                if (codeRepresentation == CodeRepresentationEnum.EdgeOneLine)
                {
                    int end = result.IndexOf("\r\n", StringComparison.Ordinal);
                    return end < 0 ? result : result[..end];
                }
                if (codeRepresentation == CodeRepresentationEnum.ManyLinesExcludingParent)
                {
                    int end = result.IndexOf("\r\n", StringComparison.Ordinal);
                    if (end < 0)
                        return "";
                    int start = end + 2;
                    if (start < result.Length && result[start] == '\t')
                        start++;
                    return result[start..].Replace("\r\n\t", "\r\n");
                }
                return result;
            }
            catch (Exception ex)
            {
                UserInteractionUtil.ShowException("Graph2TextProcessingFast.Process", ex.ToString(), ExceptionLevelEnum.Error);
                return null;
            }
            finally
            {
                // Reuse capacity, never graph data. A subsequent call may follow an edit.
                BaseEdge = null;
                Source.Clear();
                importScope = null;
                importsByTarget = null;
                localNames = null;
                linkMetas.Clear();
                nextOwners.Clear();
                sequenceBlocks.Clear();
                numberedBlocks.Clear();
                numberedSegments.Clear();
                hasNext.Clear();
                segments.Clear();
                BeenList.Clear();
                BeenList_Keyword.Clear();
                newLinesBeenList.Clear();
                newLineDescentVisitedEdges.Clear();
                VerticesDictionary.Clear();
                SubGraphVerticesDictionary.Clear();
                KeywordMatchedSubGraphEdges.Clear();
                currentMatchGraphEdgeList.Clear();
                currentMatchKeywordEdgeList.Clear();
                usedEdges.Clear();
                linkStringProcessor.Reset();
            }
        }

        private IEnumerable<IEdge> Roots()
        {
            if (shouldUseCurrentPathForFirstVertexAppend)
                return Children(BaseEdge.To);
            return FragmentRoots();
        }

        private IEnumerable<IEdge> FragmentRoots()
        {
            yield return BaseEdge;
            if (linearFragment && dict.NextAtomMeta != null)
                foreach (IEdge next in FollowNext(BaseEdge.To, null))
                    yield return next;
        }

        internal bool IsNext(IEdge edge) => dict.NextAtomMeta != null && ReferenceEquals(edge.Meta, dict.NextAtomMeta);

        internal IVertex EffectiveMeta(IEdge edge)
        {
            if (edge == null)
                return null;
            return IsNext(edge) || (linearFragment && edge == BaseEdge) ? MinusZero.Instance.Empty : edge.Meta;
        }

        private IVertex Owner(IEdge edge) =>
            IsNext(edge) && nextOwners.TryGetValue(edge, out var owner) ? owner : edge.From;

        internal bool IsLink(IEdge edge)
        {
            IVertex meta = EffectiveMeta(edge);
            if (meta == null || meta == MinusZero.Instance.Empty)
                return false;
            if (!linkMetas.TryGetValue(meta, out bool link))
                linkMetas.Add(meta, link = VertexOperations.IsLink_OldVersion(meta));
            return link;
        }

        // Follow the executor's two passes. The real Next edge stays the key of every match.
        // It continues the enclosing block, not the instruction's nested body.
        private IEnumerable<IEdge> Children(IVertex block)
        {
            var edges = block.OutEdgesRaw;
            for (int i = 0; i < edges.Count; i++)
            {
                IEdge edge = edges[i];
                if (IsNext(edge))
                {
                    if (!pathsIndexed)
                        hasNext.Add(block);
                }
                else if (ZeroCodeUtil.FilterEdgeForGraph2TextProcessing(edge))
                    yield return edge;
            }
            // During path indexing each direct child has already reported its own Next
            // edges by the time control returns here. Most blocks have none.
            if (dict.NextAtomMeta == null || hasNext.Count == 0 || (pathsIndexed && !sequenceBlocks.Contains(block)))
                yield break;
            for (int i = 0; i < edges.Count; i++)
            {
                IEdge edge = edges[i];
                if (!hasNext.Contains(edge.To) || IsNext(edge) || IsLink(edge) ||
                    !ZeroCodeUtil.FilterEdgeForGraph2TextProcessing(edge))
                    continue;
                foreach (IEdge next in FollowNext(edge.To, block))
                    yield return next;
            }
        }

        private IEnumerable<IEdge> FollowNext(IVertex first, IVertex block)
        {
            var visited = new HashSet<IVertex>(ReferenceEqualityComparer.Instance) { first };
            var pending = new Stack<IEdge>();
            IVertex current = first;
            while (true)
            {
                var outgoing = GraphUtil.GetQueryOutResult(current, dict.NextAtomMeta.Value, null);
                for (int i = outgoing.Count - 1; i >= 0; i--)
                    if (IsNext(outgoing[i]))
                        pending.Push(outgoing[i]);

                IEdge edge;
                do
                {
                    if (!pending.TryPop(out edge))
                        yield break;
                } while (edge.To == null || !visited.Add(edge.To));

                current = edge.To;
                nextOwners.TryAdd(edge, block);
                sequenceBlocks.Add(block);
                yield return edge;
            }
        }

        private EdgeQueryResult Candidates(IVertex parent, object meta, object value)
        {
            if (parent == null)
                return default;
            if ((meta == null || Equals(meta, MinusZero.Instance.Empty.Value)) && sequenceBlocks.Contains(parent))
            {
                var matches = new List<IEdge>();
                foreach (IEdge edge in Children(parent))
                    if ((meta == null || Equals(meta, EffectiveMeta(edge)?.Value)) &&
                        (value == null || GeneralUtil.CompareStrings(value, edge.To.Value)))
                        matches.Add(edge);
                return new EdgeQueryResult(matches);
            }
            return GraphUtil.GetQueryOutResult(parent, meta, value);
        }

        private string Segment(IEdge edge)
        {
            if (segments.TryGetValue(edge, out string value))
                return value;
            if (IsNext(edge) || (!shouldUseCurrentPathForFirstVertexAppend && edge == BaseEdge))
                value = ZeroCodeCommon.stringToPossiblyEscapedString(dict, edge.To.ToString());
            else
                value = GraphUtil.GetIdentyfyingQuerySubString_MetaMode(dict, edge);
            segments.Add(edge, value);
            return value;
        }

        private string ChildPath(string path, IEdge edge) =>
            path == null ? Segment(edge) : string.Concat(path, "\\", Segment(edge));

        private void IndexPaths(IEdge edge, string parentPath, int depth)
        {
            if (IsLink(edge))
                return;
            string path = ChildPath(parentPath, edge);
            bool firstVisit = BeenList.Add(edge);
            if (SubGraphVerticesDictionary.TryGetValue(edge.To, out var data))
            {
                if (depth < data.NestedLevel)
                {
                    data.LinkString = path;
                    data.NestedLevel = depth;
                    data.Incoming = edge;
                }
                else if (!firstVisit)
                    return;
            }
            else
                SubGraphVerticesDictionary.Add(edge.To, new VertexDataFast(path, depth, edge));
            foreach (IEdge child in Children(edge.To))
                IndexPaths(child, path, depth + 1);
        }

        // A continuation and the block's first instruction can have the same value.
        // Number duplicates only if a link actually needs that block's textual address.
        private void NumberSiblings(IVertex block)
        {
            var seen = new Dictionary<string, (IEdge First, int Count)>(StringComparer.Ordinal);
            foreach (IEdge edge in block == null ? FragmentRoots() : Children(block))
            {
                if (EffectiveMeta(edge) != MinusZero.Instance.Empty)
                    continue;
                string name = edge.To.ToString() ?? "";
                if (!seen.TryGetValue(name, out var entry))
                {
                    seen[name] = (edge, 1);
                    continue;
                }
                string prefix = ZeroCodeCommon.stringToPossiblyEscapedString(dict, name) + dict.SetIndexPrefix + "\"";
                if (entry.Count == 1)
                    numberedSegments[entry.First] = prefix + "1\"" + dict.SetIndexPostfix;
                numberedSegments[edge] = prefix + (entry.Count + 1) + "\"" + dict.SetIndexPostfix;
                seen[name] = (entry.First, entry.Count + 1);
            }
        }

        internal string LocalAddress(VertexDataFast target)
        {
            string path = target.LinkString;
            for (var current = target; sequenceBlocks.Count > 0 && current?.Incoming != null;)
            {
                IEdge edge = current.Incoming;
                IVertex block = edge == BaseEdge && linearFragment ? null : Owner(edge);
                if (sequenceBlocks.Contains(block))
                {
                    if (numberedBlocks.Add(block))
                        NumberSiblings(block);
                    if (numberedSegments.TryGetValue(edge, out var indexed) &&
                        path.StartsWith(current.LinkString, StringComparison.Ordinal))
                    {
                        int offset = current.LinkString.Length - Segment(edge).Length;
                        if (offset >= 0)
                            path = path[..offset] + indexed + path[current.LinkString.Length..];
                    }
                }
                if (block == null || edge == BaseEdge ||
                    !SubGraphVerticesDictionary.TryGetValue(block, out var parent) ||
                    parent.NestedLevel >= current.NestedLevel)
                    break;
                current = parent;
            }
            // The linear fragment parser places its first instruction below an unnamed root.
            // Only local addresses need this separator; absolute and imported links do not.
            return linearFragment ? dict.QuerySlash + path : path;
        }

        private void MatchKeywords(IEdge edge, string parentPath)
        {
            string path = ChildPath(parentPath, edge);
            CheckVertexIfItMachesAnyKeywordGraphs(edge, path, null);
            if (IsLink(edge) || !BeenList.Add(edge))
                return;
            foreach (IEdge child in Children(edge.To))
                MatchKeywords(child, path);
        }

        private string PathInMatch(KeywordMatchFast match, IEdge edge)
        {
            if (edge.To == match.BaseEdge.To)
                return match.BaseEdgePath;

            // Only walk parents in this match. Incoming links from other blocks can be cyclic.
            string suffix = Segment(edge);
            IVertex parent = Owner(edge);
            for (int depth = 0; depth < match.MatchedEdges.Count; depth++)
            {
                if (parent == match.BaseEdge.To)
                    return match.BaseEdgePath + "\\" + suffix;
                IEdge incoming = null;
                foreach (IEdge candidate in match.MatchedEdges)
                    if (candidate.To == parent && !IsLink(candidate))
                    {
                        incoming = candidate;
                        break;
                    }
                if (incoming == null)
                    break;
                suffix = Segment(incoming) + "\\" + suffix;
                parent = Owner(incoming);
            }
            return null;
        }

        private Match[] Placeholders(string sentence)
        {
            if (!templates.TryGetValue(sentence, out var matches))
                templates.Add(sentence, matches = KeywordSentencePlaceholderRegex.Matches(sentence).ToArray());
            return matches;
        }

        internal string TryConvertToCurrentBaseRelativeLink(string link, IVertex target)
        {
            if (!shouldUseCurrentPathForFirstVertexAppend || string.IsNullOrEmpty(link) || target?.Value == null)
                return link;
            if (localNames == null)
            {
                localNames = new(StringComparer.Ordinal);
                foreach (var pair in SubGraphVerticesDictionary)
                {
                    string name = pair.Key.Value?.ToString();
                    if (name == null)
                        continue;
                    if (!localNames.TryGetValue(name, out var list))
                        localNames.Add(name, list = new());
                    list.Add(pair.Value);
                }
            }
            if (!localNames.TryGetValue(target.Value.ToString(), out var candidates))
                return link;
            VertexDataFast best = null;
            foreach (var candidate in candidates)
            {
                string path = candidate.LinkString;
                if (string.IsNullOrEmpty(path) || (link != path && !link.EndsWith("\\" + path)))
                    continue;
                if (best == null || candidate.NestedLevel < best.NestedLevel ||
                    (candidate.NestedLevel == best.NestedLevel && path.Length < best.LinkString.Length))
                    best = candidate;
            }
            return best?.LinkString ?? link;
        }
    }
}
