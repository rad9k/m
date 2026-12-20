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
    sealed class KeywordMatchFast
    {
        public IVertex KeywordDefinition;

        public IEdge BaseEdge;

        public string BaseEdgePath;

        public int BaseEdgePathLength;

        public IList<IEdge> MatchedEdges;
        public IList<IEdge> MatchedKeywordEdges;

        public bool DoKeywordDefinitionContainLocalRoot;

        public bool DoKeywordDefinitionContainStartInLocalRoot;

        public bool DoKeywordDefinitionContainCRLF;

        public bool IsStartInLocalRoot;

        public string NewValue;

        public int RootIndent;

        public bool OmitIndent;

        public KeywordMatchFast(IVertex definition, Graph2TextProcessingFast processing)
        {
            KeywordDefinition = definition;

            if (KeywordDefinition.Value.ToString().Contains("\r\n"))
                DoKeywordDefinitionContainCRLF = true;

            MatchedEdges = new List<IEdge>();
            MatchedKeywordEdges = new List<IEdge>();

            if (processing.DoKeywordDefinitionContainLocalRoot_Dictionary.ContainsKey(KeywordDefinition))
                DoKeywordDefinitionContainLocalRoot = processing.DoKeywordDefinitionContainLocalRoot_Dictionary[KeywordDefinition];
            else
            {
                if (GraphUtil.DeepFindOneByMeta(KeywordDefinition, "$$LocalRoot", false) != null)
                    DoKeywordDefinitionContainLocalRoot = true;

                processing.DoKeywordDefinitionContainLocalRoot_Dictionary.Add(KeywordDefinition, DoKeywordDefinitionContainLocalRoot);
            }

            if (processing.DoKeywordDefinitionContainStartInLocalRoot_Dictionary.ContainsKey(KeywordDefinition))
                DoKeywordDefinitionContainStartInLocalRoot = processing.DoKeywordDefinitionContainStartInLocalRoot_Dictionary[KeywordDefinition];
            else
            {
                if (GraphUtil.DeepFindOneByMeta(KeywordDefinition, "$$StartInLocalRoot", false) != null)
                    DoKeywordDefinitionContainStartInLocalRoot = true;

                processing.DoKeywordDefinitionContainStartInLocalRoot_Dictionary.Add(KeywordDefinition, DoKeywordDefinitionContainStartInLocalRoot);
            }
        }
    }

    class KeywordPlaceholderFast
    {
        public IEdge PatternEdge;
        public IVertex PatternVertex;
    }

    sealed class VertexDataFast
    {
        public string LinkString;
        public int NestedLevel;
        public bool VertexHasBeenAppendedAsNew;
        public IEdge Incoming;

        public VertexDataFast(string path, int depth, IEdge incoming = null)
        {
            LinkString = path;
            NestedLevel = depth;
            Incoming = incoming;
        }
    }

    class KeywordManyRootFast
    {
        public IEdge RootEdge;
    }

    internal sealed partial class Graph2TextProcessingFast
    {
        private static bool IsAnyKeywordMeta(
            IVertex meta)
        {
            return GraphUtil.GetValueAndCompareStrings(
                meta,
                "(?<ANY>)");
        }

        private static bool IsLastKeywordMeta(
            IVertex meta)
        {
            return GraphUtil.GetValueAndCompareStrings(
                meta,
                "(?<LAST>)");
        }

        public static bool IsKeywordVertexWildcard(IVertex v)
        {
            return v?.Value is string value &&
                value.StartsWith(
                    "(?<",
                    StringComparison.Ordinal);
        }

        public bool GetGraphMatch(IVertex parentToCheck, IEdge keywordEdge)
        {
            return GetGraphMatch(
                parentToCheck,
                keywordEdge,
                null);
        }

        private bool GetGraphMatch(
            IVertex parentToCheck,
            IEdge keywordEdge,
            IVertex expectedLastMeta)
        {
            if (ZeroCodeUtil.IsDoubleDolarMeta(keywordEdge))
                return true;

            if (!patternFlags.TryGetValue(keywordEdge, out var flags))
            {
                flags = (GraphUtil.ExistQueryOut(keywordEdge.To, "$$KeywordManyRoot", null),
                         GraphUtil.ExistQueryOut(keywordEdge.To, "$$LocalRoot", null));
                patternFlags.Add(keywordEdge, flags);
            }
            var (isManyRoot, isLocalRoot) = flags;
            object metaQuery = null;

            if (IsLastKeywordMeta(keywordEdge.Meta))
                metaQuery = expectedLastMeta?.Value;
            else if (!IsAnyKeywordMeta(keywordEdge.Meta))
                metaQuery = keywordEdge.Meta?.Value;

            object toQuery =
                IsKeywordVertexWildcard(keywordEdge.To)
                    ? null
                    : keywordEdge.To?.Value;

            var searchResults = Candidates(parentToCheck, metaQuery, toQuery);
            bool matchedAny = false;

            for (int resultIndex = 0;
                resultIndex < searchResults.Count;
                resultIndex++)
            {
                IEdge searchResult =
                    searchResults[resultIndex];

                // A wildcard on the instruction body must not consume its continuation.
                if (usedEdges.Contains(searchResult) ||
                    (IsNext(searchResult) && !ReferenceEquals(Owner(searchResult), parentToCheck)) ||
                    !ZeroCodeUtil.FilterEdgeForGraph2TextProcessing(searchResult))
                    continue;

                if (!KeywordEdgeMatchesGraphEdge(
                    keywordEdge,
                    searchResult,
                    expectedLastMeta))
                    continue;

                int checkpoint =
                    currentMatchGraphEdgeList.Count;
                AddCurrentKeywordMatch(
                    keywordEdge,
                    searchResult);

                if (!KeywordEdgeUsesLinkTarget(
                    keywordEdge,
                    searchResult))
                {
                    bool childrenMatched = true;

                    foreach (IEdge subKeywordEdge in
                        keywordEdge.To.OutEdgesRaw)
                        if (!ZeroCodeUtil.IsDoubleDolarMeta(
                            subKeywordEdge) &&
                            !GetGraphMatch(
                                searchResult.To,
                                subKeywordEdge,
                                null))
                        {
                            childrenMatched = false;
                            break;
                        }

                    if (!childrenMatched)
                    {
                        RollbackCurrentKeywordMatch(
                            checkpoint);
                        continue;
                    }
                }

                matchedAny = true;

                if (!isManyRoot)
                    return true;
            }

            return matchedAny ||
                isManyRoot ||
                isLocalRoot;
        }

        readonly HashSet<IEdge> usedEdges = new(ReferenceEqualityComparer.Instance);
        readonly List<IEdge> currentMatchGraphEdgeList = new();
        readonly List<IEdge> currentMatchKeywordEdgeList = new();

        private bool KeywordEdgeMatchesGraphEdge(
            IEdge keywordEdge,
            IEdge graphEdge,
            IVertex expectedLastMeta)
        {
            if (keywordEdge == null ||
                graphEdge == null)
                return false;

            if (IsLastKeywordMeta(keywordEdge.Meta))
            {
                if (expectedLastMeta == null ||
                    !ReferenceEquals(
                        EffectiveMeta(graphEdge),
                        expectedLastMeta))
                    return false;
            }
            else if (!IsAnyKeywordMeta(keywordEdge.Meta) &&
                !ReferenceEquals(
                    EffectiveMeta(graphEdge),
                    keywordEdge.Meta))
                return false;

            if (IsKeywordVertexWildcard(
                keywordEdge.To))
                return true;

            if (KeywordEdgeUsesLinkTarget(
                keywordEdge,
                graphEdge))
                return ReferenceEquals(
                    graphEdge.To,
                    keywordEdge.To);

            return GraphUtil.GetValueAndCompareStrings(
                graphEdge.To,
                keywordEdge.To);
        }

        private bool KeywordEdgeUsesLinkTarget(
            IEdge keywordEdge,
            IEdge graphEdge)
        {
            if (IsAnyKeywordMeta(keywordEdge.Meta) ||
                IsLastKeywordMeta(keywordEdge.Meta))
                return IsLink(
                    graphEdge);

            return IsLink(
                keywordEdge);
        }

        private void AddCurrentKeywordMatch(
            IEdge keywordEdge,
            IEdge graphEdge)
        {
            usedEdges.Add(graphEdge);
            currentMatchKeywordEdgeList.Add(keywordEdge);
            currentMatchGraphEdgeList.Add(graphEdge);
        }

        private void RollbackCurrentKeywordMatch(
            int checkpoint)
        {
            int removeCount =
                currentMatchGraphEdgeList.Count -
                checkpoint;

            if (removeCount <= 0)
                return;

            for (int i = checkpoint; i < currentMatchGraphEdgeList.Count; i++)
                usedEdges.Remove(currentMatchGraphEdgeList[i]);
            currentMatchGraphEdgeList.RemoveRange(
                checkpoint,
                removeCount);
            currentMatchKeywordEdgeList.RemoveRange(
                checkpoint,
                removeCount);
        }

        private readonly Dictionary<IEdge, (bool Many, bool Local)> patternFlags = new(ReferenceEqualityComparer.Instance);

        public IList<IEdge> MatchGraphs(IEdge edgeToCheck, IVertex keywordToCompare, out string newValueString)
        {
            linkMetas.Clear();
            patternFlags.Clear();
            var matches = TryMatch(edgeToCheck, keywordToCompare, out newValueString);
            return matches?.ToArray();
        }

        private List<IEdge> TryMatch(IEdge edgeToCheck, IVertex keywordToCompare, out string newValueString)
        {
            newValueString = null;
            currentMatchGraphEdgeList.Clear();
            currentMatchKeywordEdgeList.Clear();
            usedEdges.Clear();
            if (keywordToCompare == null || !dict.FirstEdges.TryGetValue(keywordToCompare, out IEdge firstKeywordEdge))
                firstKeywordEdge = keywordToCompare == null ? null : FormalTextLanguageDictionariesFast.FirstStructuralEdge(keywordToCompare);

            if (firstKeywordEdge == null ||
                !KeywordEdgeMatchesGraphEdge(
                    firstKeywordEdge,
                    edgeToCheck,
                    null))
                return currentMatchGraphEdgeList;

            AddCurrentKeywordMatch(
                firstKeywordEdge,
                edgeToCheck);

            if (IsAnyKeywordMeta(
                firstKeywordEdge.Meta) &&
                GraphUtil.GetValueAndCompareStrings(
                    firstKeywordEdge.To,
                    "(?<ANY>)") &&
                edgeToCheck.To?.Value != null)
                newValueString =
                    edgeToCheck.To.Value.ToString();

            if (!KeywordEdgeUsesLinkTarget(
                firstKeywordEdge,
                edgeToCheck))
                foreach (IEdge nestedKeywordEdge in
                    firstKeywordEdge.To.OutEdgesRaw)
                    if (!ZeroCodeUtil.IsDoubleDolarMeta(
                        nestedKeywordEdge) &&
                        !GetGraphMatch(
                            edgeToCheck.To,
                            nestedKeywordEdge,
                            null))
                        return null;

            bool isNamedImport =
                ReferenceEquals(
                    keywordToCompare,
                    dict.Import?.keywordVertex) ||
                ReferenceEquals(
                    keywordToCompare,
                    dict.ImportMeta?.keywordVertex);

            foreach (IEdge keywordEdge in
                keywordToCompare)
            {
                if (ReferenceEquals(
                    keywordEdge,
                    firstKeywordEdge) ||
                    ZeroCodeUtil.IsDoubleDolarMeta(
                        keywordEdge))
                    continue;

                IVertex expectedLastMeta =
                    isNamedImport &&
                    IsLastKeywordMeta(
                        keywordEdge.Meta)
                        ? edgeToCheck.To
                        : null;

                if (!GetGraphMatch(
                    Owner(edgeToCheck),
                    keywordEdge,
                    expectedLastMeta))
                    return null;
            }

            return currentMatchGraphEdgeList;
        }
        public void CheckVertexIfItMachesAnyKeywordGraphs(IEdge edgeToCheck, string path, IEdge edgeToCheck_parent)
        {
            bool found = false;

            if (EffectiveMeta(edgeToCheck) != null &&
                dict.ByMeta.TryGetValue(
                    EffectiveMeta(edgeToCheck),
                    out List<IVertex> keywordDefinitions))
            {
                foreach (IVertex keywordTo in
                    keywordDefinitions)
                {
                    if (CheckMatchForKeywordAndAddKeywordMatchIfThereIsMatch(edgeToCheck, path, edgeToCheck_parent, keywordTo))
                        found = true;
                }

            }

            if (!found)
            {
                EdgeQueryResult isEdges =
                    GraphUtil.GetQueryOutResult(
                        edgeToCheck.To,
                        "$Is",
                        null);

                for (int isEdgeIndex = 0;
                    isEdgeIndex < isEdges.Count;
                    isEdgeIndex++)
                {
                    IEdge isEdge =
                        isEdges[isEdgeIndex];

                    if (isEdge.To != null &&
                        dict.ByType.TryGetValue(
                            isEdge.To,
                            out List<IVertex>
                                anyMetaKeywordDefinitions))
                    {
                        foreach (IVertex keywordTo in
                            anyMetaKeywordDefinitions)
                        {
                            CheckMatchForKeywordAndAddKeywordMatchIfThereIsMatch(edgeToCheck, path, edgeToCheck_parent, keywordTo);
                        }

                    }
                }
            }
        }

        private bool CheckMatchForKeywordAndAddKeywordMatchIfThereIsMatch(IEdge edgeToCheck, string path, IEdge edgeToCheck_parent, IVertex keywordVertex)
        {
            bool thereWasMatch = false;

            string newValueKeyword;

            IList<IEdge> matchedEdges = TryMatch(edgeToCheck, keywordVertex, out newValueKeyword);

            if (matchedEdges != null && matchedEdges.Count > 0)
            {
                thereWasMatch = true;

                KeywordMatchFast match = new KeywordMatchFast(keywordVertex, this);

                if (newValueKeyword != null)
                    match.NewValue = newValueKeyword;

                match.BaseEdge = edgeToCheck;
                match.BaseEdgePath = path;

                match.BaseEdgePathLength = match.BaseEdgePath.AsSpan().Count('\\');

                if (!GraphUtil.GetValueAndCompareStrings(EffectiveMeta(edgeToCheck), "$Empty") && match.DoKeywordDefinitionContainStartInLocalRoot)
                    match.IsStartInLocalRoot = true;

                for (int matchedEdgeIndex = 0;
                    matchedEdgeIndex < matchedEdges.Count;
                    matchedEdgeIndex++)
                {
                    IEdge e =
                        matchedEdges[matchedEdgeIndex];
                    match.MatchedEdges.Add(e);
                    match.MatchedKeywordEdges.Add(
                        currentMatchKeywordEdgeList[
                            matchedEdgeIndex]);

                    if (KeywordMatchedSubGraphEdges.TryGetValue(e, out KeywordMatchFast oldMatch))
                    {
                        if (match.BaseEdge.To == e.To)
                        {
                            if (oldMatch.BaseEdge == match.BaseEdge)
                            {
                                if (match.BaseEdgePathLength < oldMatch.BaseEdgePathLength)
                                {
                                    oldMatch.BaseEdgePath = match.BaseEdgePath;
                                    oldMatch.BaseEdgePathLength = match.BaseEdgePathLength;
                                }
                            }
                            else
                            {
                                KeywordMatchedSubGraphEdges[e] = match;
                            }
                        }
                    }
                    else
                        KeywordMatchedSubGraphEdges.Add(e, match);
                }
            }
            return thereWasMatch;
        }
    }

}
