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
    class getLinkStringProcessing
    {
        IVertex Vertex;

        Graph2TextProcessing zcg2sp;

        HashSet<IVertex> linkBeenList;
        Dictionary<IVertex, int> shortestPathToVertex;

        IEdge parent;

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

        public string Process(FormalTextLanguageDictinaries _dict, Graph2TextProcessing _zcg2sp, IVertex v, IEdge _parent)
        {
            dict = _dict;

            zcg2sp = _zcg2sp;

            parent = _parent;

            Vertex = v;

            if (_parent != null)
            {
                string contextualShortcut;
                int matchingContextCount;
                bool hasContextualShortcut =
                    TryGetParentIsContextualShortcut(
                        v,
                        _parent,
                        out contextualShortcut,
                        out matchingContextCount);

                if (hasContextualShortcut)
                {
                    return (v.Value.ToString());
                }
            }

            if (_parent != null)
            {
                bool childShortcutMatches = false;

                if (v?.Value != null && _parent.Meta != null)
                    foreach (IEdge e in
                        GraphUtil.GetQueryOut(
                            _parent.Meta,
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


            if (zcg2sp.VerticesDictionary.TryGetValue(
                v,
                out VertexData cachedVertex))
                return cachedVertex.LinkString;

            linkBeenList = new HashSet<IVertex>();
            shortestPathToVertex = new Dictionary<IVertex, int>();

            shortestLink = "LINK NOT FOUND";
            shortestLinkLength = 99999;

            // linkBeenList.Clear();       

            bool isMetaDirect = false;

            GetLinkString_Recurrect(v, new List<IEdge>(), ref isMetaDirect);


            if (shortestLinkLength != 99999)
            {
                zcg2sp.VerticesDictionary.Add(v, new VertexData(shortestLink, shortestLinkLength));
            }

            if (shortestLinkLength == 99999 &&
                zcg2sp.SubGraphVerticesDictionary.TryGetValue(
                    v,
                    out VertexData subGraphVertex))
            {
                return subGraphVertex.LinkString;
            }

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

        public static string GetStringFromEdgesList(FormalTextLanguageDictinaries dict, Graph2TextProcessing processing, List<IEdge> edgesList, bool isImportMeta, bool isRelativeToImport = false)
        {
            StringBuilder s = new StringBuilder();

            bool wasPrevious = false;

            for (int x = edgesList.Count - 1; x != -1; x--)
            {
                IEdge e = edgesList[x];

                if (wasPrevious)
                    s.Append("\\");

                if (e.Meta != null && e.To == null)
                    s.Append(ZeroCodeCommon.stringToPossiblyEscapedString(dict, e.Meta.Value.ToString()));

                StringBuilder toAppend = new StringBuilder();
                string possibleMetaSeparator = "";

                if (e.To != null)
                {
                    bool forceMetaInLink =
                        GraphUtil.HasForceMetaInLinkMarker(e.Meta);
                    bool useMetaOnly =
                        forceMetaInLink &&
                        GraphUtil.IsMetaOnlyEnoughToIdentifyEdge(e);
                    bool forceMetaAndTo =
                        forceMetaInLink &&
                        !useMetaOnly &&
                        !Graph2TextProcessing.IsNullOrEmpty(e.Meta);

                    if (useMetaOnly)
                    {
                        Append(dict, toAppend, e.Meta);
                    }
                    else if (isImportMeta)
                    {
                        if (forceMetaAndTo)
                        {
                            Append(dict, toAppend, e.Meta);
                            toAppend.Append(dict.MetaSeparator);
                        }
                        else if (!VertexOperations.IsToVertexEnoughToIdentifyEdge(e.From, e.To)
                            && !Graph2TextProcessing.IsNullOrEmpty(e.Meta))
                        {
                            Append(dict, toAppend, e.Meta);

                            toAppend.Append(dict.MetaSeparator);
                        }

                        Append(dict, toAppend, e.To);

                    }
                    else
                    {
                        if (e.Meta == null || GeneralUtil.CompareStrings(e.Meta, "$Empty"))
                        {
                            if (isRelativeToImport)
                                possibleMetaSeparator = dict.MetaSeparator;
                            Append(dict, toAppend, e.To);
                        }
                        else
                        {
                            if (forceMetaAndTo)
                            {
                                Append(dict, toAppend, e.Meta);
                                toAppend.Append(dict.MetaSeparator);
                            }
                            else if (!VertexOperations.IsToVertexEnoughToIdentifyEdge(e.From, e.To))
                            {
                                Append(dict, toAppend, e.Meta);

                                if (Graph2TextProcessing.IsNullOrEmpty(e.To))
                                    toAppend.Append(dict.MetaSeparator);
                                else if (isRelativeToImport)
                                    possibleMetaSeparator = dict.MetaSeparator;
                                else
                                    toAppend.Append(dict.MetaSeparator);
                            }
                            else if (isRelativeToImport)
                                possibleMetaSeparator = dict.MetaSeparator;

                            Append(dict, toAppend, e.To);
                        }
                    }

                    bool isToEnough = VertexOperations.IsToVertexEnoughToIdentifyEdge(e.From, e.To);
                    bool isMetaAndToEnough = VertexOperations.IsMetaAndToVertexEnoughToIdentifyEdge(e.From, e.Meta, e.To);

                    if (useMetaOnly)
                        s.Append(possibleMetaSeparator + toAppend.ToString() + dict.MetaSeparator);
                    else if (isMetaAndToEnough)
                        s.Append(possibleMetaSeparator + toAppend.ToString());
                    else
                    {
                        int pos = 0;

                        IEdge result;
                        IList<IEdge> results;

                        e.From.QueryOutEdges(e.Meta.Value, e.To.Value, out result, out results);


                        if (results != null)
                        {
                            while (pos < results.Count)
                            {
                                IVertex target =
                                    results[pos].To;
                                pos++;
                                if (target == e.To)
                                    break;
                            }
                        }
                        else if (result != null)
                        {
                            pos = 1;
                        }

                        s.Append(possibleMetaSeparator + toAppend.ToString() + dict.SetIndexPrefix + "\"" + pos + "\"" + dict.SetIndexPostfix);
                    }
                }

                wasPrevious = true;
            }

            return s.ToString();
        }

        void GetLinkString_Recurrect(IVertex v, List<IEdge> edgesList, ref bool isMetaDirect)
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
                isMetaDirect = false;

                string s = "";
                if (edgesList.Count > 0)
                    s = GetStringFromEdgesList(dict, zcg2sp, edgesList, false, false);

                checkIfNewBest(edgesList.Count, false, s);

                return;
            }

            if (zcg2sp.TryGetImportMetas(
                v,
                out IList<IVertex> importMetas))
            {
                foreach (IVertex ikv in importMetas)
                        if (GeneralUtil.CompareStrings(ikv.Value, "$ImportDirect"))
                        {
                            if (edgesList.Count > 0)
                            {
                                string s = GetStringFromEdgesList(dict, zcg2sp, edgesList, false, true);

                                if (ImportLinkResolvesToTarget(s, true, false, v))
                                {
                                    isMetaDirect = false;

                                    checkIfNewBest(edgesList.Count, false, s);

                                    return;
                                }
                            }
                        }
                        else if (GeneralUtil.CompareStrings(ikv.Value, "$ImportDirectMeta"))
                        {
                            if (edgesList.Count > 0)
                            {
                                string s = GetStringFromEdgesList(dict, zcg2sp, edgesList, true, true);

                                if (ImportLinkResolvesToTarget(s, true, true, v))
                                {
                                    isMetaDirect = true;

                                    checkIfNewBest(edgesList.Count, true, s);

                                    return;
                                }
                            }
                        }
                        else
                        {
                            bool isMeta = false;

                            //if (ikv.Get(false, @"$Is:$ImportMeta") != null)
                            if (GraphUtil.ExistQueryOut(ikv, "$Is", "$ImportMeta"))
                                isMeta = true;

                            IEdge ee = new EdgeBase(null, ikv, null);
                            edgesList.Add(ee);
                            string s = GetStringFromEdgesList(dict, zcg2sp, edgesList, isMeta, true);
                            int candidateLength = edgesList.Count;
                            edgesList.RemoveAt(edgesList.Count - 1);

                            if (ImportLinkResolvesToTarget(s, false, isMeta, null))
                            {
                                isMetaDirect = isMeta;

                                checkIfNewBest(candidateLength, isMeta, s);

                                return;
                            }
                        }

                }

            linkBeenList.Add(v);

            foreach (IEdge e in v.InEdgesRaw)
            {
                if (VertexOperations.IsLink_OldVersion(e))
                    continue;

                bool alreadyVisited = linkBeenList.Contains(e.From);

                if (!alreadyVisited)
                {
                    edgesList.Add(e);

                    bool _isMetaDirect = false;

                    GetLinkString_Recurrect(e.From, edgesList, ref _isMetaDirect);

                    edgesList.RemoveAt(edgesList.Count - 1);
                }
            }

            linkBeenList.Remove(v);
        }

        bool ImportLinkResolvesToTarget(
            string candidate,
            bool isDirect,
            bool isMeta,
            IVertex directImportRoot)
        {
            if (string.IsNullOrEmpty(candidate) || dict == null)
                return false;

            IVertex resolved = isDirect
                ? ResolveDirectImport(directImportRoot, candidate, isMeta)
                : ResolveNamedImport(candidate, isMeta);

            return ReferenceEquals(resolved, Vertex);
        }

        IVertex ResolveDirectImport(
            IVertex importRoot,
            string candidate,
            bool isMeta)
        {
            if (importRoot == null)
                return null;

            if (isMeta)
                return importRoot.Get(false, candidate);

            return importRoot.Get(true, candidate);
        }

        IVertex ResolveNamedImport(string candidate, bool isMeta)
        {
            ZeroCodeUtil.GetQueryFirstAndSecondPart(
                dict,
                candidate,
                out string firstPart,
                out string secondPart);

            if (secondPart == null || firstPart == null)
                return null;

            IVertex importRoot = isMeta
                ? dict.importMetaList.Get(false, firstPart + ":")
                : dict.importList.Get(false, firstPart + ":");

            if (importRoot == null)
                return null;

            return isMeta
                ? importRoot.Get(false, secondPart)
                : importRoot.Get(true, secondPart);
        }

        private void checkIfNewBest(int candidateLength, bool _isMetaDirect, string returnedLink)
        {
            if (returnedLink != null)
            {
                bool canUse = true;
                string properVertexLink = "<not-in-subgraph>";
                string toTestLink = returnedLink;
                bool subGraphContainsVertex =
                    this.zcg2sp.SubGraphVerticesDictionary.ContainsKey(Vertex);

                if (subGraphContainsVertex)
                {
                    canUse = false;

                    properVertexLink = this.zcg2sp.SubGraphVerticesDictionary[Vertex].LinkString;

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

                //if (r.Length < shortestLinkLength)
                bool isBestCandidate = candidateLength < shortestLinkLength && canUse;

                if (isBestCandidate)
                {
                    shortestLink = returnedLink;
                    //shortestLinkLength = shortestLink.Length;
                    shortestLinkLength = candidateLength; // worse approach
                }
            }
        }
    }

    class getLinkStringProcessing_FromRoot
    {
        public string Process(FormalTextLanguageDictinaries _dict, Graph2TextProcessing _zcg2sp, IVertex v)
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

            return getLinkStringProcessing.GetStringFromEdgesList(
                _dict,
                _zcg2sp,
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

            HashSet<IVertex> visited = new HashSet<IVertex>();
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

    class KeywordMatch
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

        public string newValue;

        public int tabTimesForRootVertex;

        public bool WasHereTabAddingOmmit; // XXX yeah this is esoteric stuff. for "Y"
                                           //a +< a || "m"{
                                           //c||"x"{
                                           //}
                                           //}	

        public KeywordMatch(IVertex _KeywordDefinition, Graph2TextProcessing processing)
        {
            KeywordDefinition = _KeywordDefinition;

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

    class KeywordPlaceholderData
    {
        public IEdge PatternEdge;
        public IVertex PatternVertex;
    }

    class VertexData
    {
        public string LinkString;
        public int NestedLevel;
        public bool VertexHasBeenAppendedAsNew;

        public VertexData(String s, int l)
        {
            LinkString = s;
            NestedLevel = l;
            VertexHasBeenAppendedAsNew = false;
        }
    }

    class KeywordManyRootData
    {
        public IEdge RootEdge;
    }

    class Graph2TextProcessing
    {
        static readonly Regex KeywordSentencePlaceholderRegex =
            new Regex(@"\(\?(A)?(V)?<[a-zA-Z0-9_]+>\)");

        public IEdge BaseEdge;

        public HashSet<IEdge> BeenList;
        public HashSet<IEdge> BeenList_Keyword;

        HashSet<IEdge> newLinesBeenList;

        HashSet<IEdge> newLineDescentVisitedEdges;

        public StringBuilder Source;

        public IDictionary<IVertex, IList<IVertex>> Imports;
        private IDictionary<IVertex, IList<IVertex>>
            reverseImportSource;
        private Dictionary<IVertex, IList<IVertex>>
            importMetasByVertex;

        public IDictionary<IVertex, VertexData> VerticesDictionary;
        public IDictionary<IVertex, VertexData> SubGraphVerticesDictionary;
        public IDictionary<IEdge, KeywordMatch> KeywordMatchedSubGraphEdges;

        public IDictionary<IVertex, bool> DoKeywordDefinitionContainLocalRoot_Dictionary;
        public IDictionary<IVertex, bool> DoKeywordDefinitionContainStartInLocalRoot_Dictionary;
        IDictionary<IVertex, KeywordManyRootData> keywordManyRootDictionary;

        IVertex FormalTextLanguage;
        IList<IVertex> newVertexKeywordVertexList;
        IList<IVertex> emptyKeywordVertexList;

        FormalTextLanguageDictinaries dict;
        bool shouldUseCurrentPathForFirstVertexAppend;
        private readonly getLinkStringProcessing
            linkStringProcessor =
                new getLinkStringProcessing();
        private readonly Dictionary<IVertex, IEdge>
            firstStructuralKeywordEdgeByDefinition =
                new Dictionary<IVertex, IEdge>(
                    ReferenceEqualityComparer.Instance);
        private readonly Dictionary<IVertex, List<IVertex>>
            keywordDefinitionsByFirstMeta =
                new Dictionary<IVertex, List<IVertex>>(
                    ReferenceEqualityComparer.Instance);
        private readonly Dictionary<IVertex, List<IVertex>>
            anyMetaKeywordDefinitionsByIsTarget =
                new Dictionary<IVertex, List<IVertex>>(
                    ReferenceEqualityComparer.Instance);
        private readonly Dictionary<IVertex,
            Dictionary<string, KeywordPlaceholderData>>
                keywordPlaceholderCache =
                    new Dictionary<IVertex,
                        Dictionary<string, KeywordPlaceholderData>>(
                            ReferenceEqualityComparer.Instance);

        public Graph2TextProcessing(IVertex formalTextLanguage)
        {
            FormalTextLanguage = formalTextLanguage;

            newVertexKeywordVertexList = ZeroCodeUtil.GetFilteredKeywordList(FormalTextLanguage, "$$NewVertexKeyword");
            emptyKeywordVertexList = ZeroCodeUtil.GetFilteredKeywordList(FormalTextLanguage, "$$EmptyKeyword");

            dict = DictionariesForFormalTextLanguageFactory.Get(formalTextLanguage);

            BuildKeywordIdentityIndexes();
        }

        private void BuildKeywordIdentityIndexes()
        {
            IVertex keywordsVertex =
                GraphUtil.GetQueryOutFirst(
                    FormalTextLanguage,
                    "Keywords",
                    null);

            if (keywordsVertex == null)
                return;

            EdgeQueryResult keywordEdges =
                GraphUtil.GetQueryOutResult(
                    keywordsVertex,
                    "$Keyword",
                    null);

            for (int index = 0;
                index < keywordEdges.Count;
                index++)
            {
                IVertex keywordDefinition =
                    keywordEdges[index].To;
                IEdge firstStructuralEdge =
                    GetFirstStructuralKeywordEdge(
                        keywordDefinition);

                if (firstStructuralEdge == null ||
                    firstStructuralEdge.Meta == null)
                    continue;

                if (!IsAnyKeywordMeta(
                    firstStructuralEdge.Meta))
                {
                    AddKeywordToIdentityIndex(
                        keywordDefinitionsByFirstMeta,
                        firstStructuralEdge.Meta,
                        keywordDefinition);
                    continue;
                }

                IEdge isEdge =
                    GraphUtil.GetQueryOutResult(
                        firstStructuralEdge.To,
                        "$Is",
                        null)
                    .FirstOrDefault;

                if (isEdge?.To != null)
                    AddKeywordToIdentityIndex(
                        anyMetaKeywordDefinitionsByIsTarget,
                        isEdge.To,
                        keywordDefinition);
            }
        }

        private static void AddKeywordToIdentityIndex(
            Dictionary<IVertex, List<IVertex>> index,
            IVertex key,
            IVertex keywordDefinition)
        {
            if (!index.TryGetValue(
                key,
                out List<IVertex> definitions))
            {
                definitions = new List<IVertex>();
                index.Add(key, definitions);
            }

            definitions.Add(keywordDefinition);
        }

        private IEdge GetFirstStructuralKeywordEdge(
            IVertex keywordDefinition)
        {
            if (keywordDefinition == null)
                return null;

            if (firstStructuralKeywordEdgeByDefinition.TryGetValue(
                keywordDefinition,
                out IEdge cached))
                return cached;

            IEdge firstStructuralEdge = null;

            foreach (IEdge edge in keywordDefinition)
                if (!ZeroCodeUtil.IsDoubleDolarMeta(edge))
                {
                    firstStructuralEdge = edge;
                    break;
                }

            firstStructuralKeywordEdgeByDefinition.Add(
                keywordDefinition,
                firstStructuralEdge);

            return firstStructuralEdge;
        }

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

        internal bool TryGetImportMetas(
            IVertex vertex,
            out IList<IVertex> importMetas)
        {
            importMetas = null;

            if (!ReferenceEquals(
                    reverseImportSource,
                    Imports))
            {
                BuildReverseImportDictionary();
            }

            return importMetasByVertex != null &&
                importMetasByVertex.TryGetValue(
                    vertex,
                    out importMetas);
        }

        private void BuildReverseImportDictionary()
        {
            reverseImportSource = Imports;
            importMetasByVertex =
                new Dictionary<IVertex,
                    IList<IVertex>>(
                        ReferenceEqualityComparer.Instance);

            if (Imports == null)
                return;

            foreach (KeyValuePair<IVertex,
                IList<IVertex>> import in Imports)
                foreach (IVertex importedVertex in
                    import.Value)
                {
                    if (!importMetasByVertex.TryGetValue(
                        importedVertex,
                        out IList<IVertex> metas))
                    {
                        metas = new List<IVertex>();
                        importMetasByVertex.Add(
                            importedVertex,
                            metas);
                    }

                    metas.Add(import.Key);
                }
        }

        string Tab = "\t";

        string NewLine = "\r\n";

        internal string TryConvertToCurrentBaseRelativeLink(string linkToConvert, IVertex linkedVertex)
        {
            if (!shouldUseCurrentPathForFirstVertexAppend)
                return linkToConvert;

            if (string.IsNullOrEmpty(linkToConvert))
                return linkToConvert;

            if (linkedVertex == null || linkedVertex.Value == null || SubGraphVerticesDictionary == null)
                return linkToConvert;

            string matchingLocalAlias = SubGraphVerticesDictionary
                .Where(kvp => kvp.Key != null
                    && kvp.Key.Value != null
                    && kvp.Value != null
                    && !string.IsNullOrEmpty(kvp.Value.LinkString)
                    && GeneralUtil.CompareStrings(kvp.Key.Value, linkedVertex.Value)
                    && (linkToConvert == kvp.Value.LinkString || linkToConvert.EndsWith("\\" + kvp.Value.LinkString)))
                .OrderBy(kvp => kvp.Value.NestedLevel)
                .ThenBy(kvp => kvp.Value.LinkString.Length)
                .Select(kvp => kvp.Value.LinkString)
                .FirstOrDefault();

            if (matchingLocalAlias != null)
                return matchingLocalAlias;

            return linkToConvert;
        }

        void SourceAppend(string s)
        {
            if (s.Contains("\r\n"))
            {
                string NewLineStringPlusNewLine = getNewLineAndTabsString();

                s = s.Replace("\r\n", NewLineStringPlusNewLine);
            }

            Source.Append(s);

            //if(log)
            //  m0.MinusZero.Instance.Log(1, "SourceAppend", s);
        }

        void ImportImports(IVertex baseVertex)
        {
            foreach (IEdge e in baseVertex.GetAll(false, "{$Is:$ImportMeta}:"))
                ImportImports_internal(e);

            foreach (IEdge e in baseVertex.GetAll(false, "{$Is:$Import}:"))
                ImportImports_internal(e);
        }

        private void ImportImports_internal(IEdge e)
        {
            reverseImportSource = null;

            if (Imports.ContainsKey(e.Meta))
            {
                IList<IVertex> list = Imports[e.Meta];

                if (!list.Contains(e.To))
                    list.Add(e.To);
            }
            else
            {
                IList<IVertex> l = new List<IVertex>();

                l.Add(e.To);

                Imports.Add(e.Meta, l);
            }
        }

        int tabTimes;

        string getNewLineAndTabsString()
        {
            StringBuilder sb = new StringBuilder();

            if (AppendNewLines_remember > 0)
                while (AppendNewLines_remember > 0)
                {
                    AppendNewLines_remember--;
                    sb.Append(NewLine);
                }

            sb.Append(NewLine);

            for (int i = 0; i < tabTimes; i++)
                sb.Append(Tab);

            return sb.ToString();
        }

        bool ommitOnce_AppendNewLineAndTabs = false;

        void AppendNewLineAndTabs()
        {
            // SourceAppend(getNewLineAndTabsString()); << no as SourceAppend adds getNewLineAndTabsString() on its own

            if (!ommitOnce_AppendNewLineAndTabs)
            {
                Source.Append(getNewLineAndTabsString());
            }

            ommitOnce_AppendNewLineAndTabs = false;
        }


        int AppendNewLines_remember = 0;

        bool IsNewLineEdge(IEdge e)
        {
            return e != null && e.Meta != null && GeneralUtil.CompareStrings(e.Meta.Value, "$NewLine");
        }

        bool AppendNewLines_onlyRemember(IEdge e)
        {
            if (IsNewLineEdge(e))
            {
                if (!newLinesBeenList.Contains(e))
                {
                    AppendNewLines_remember++;
                    newLinesBeenList.Add(e);

                    return true;
                }

                return false;
            }

            return false;
        }

        bool AppendNewLines(IEdge e)
        {
            if (IsNewLineEdge(e))
            {
                if (!newLinesBeenList.Contains(e))
                {
                    AppendNewLines_remember++;
                    newLinesBeenList.Add(e);

                    return true;
                }

                return false;
            }

            return false;
        }

        void AppendAsLink(IVertex v, IEdge parent, bool hideLinkPrefix)
        {
            string toAppend;

            if (v == BaseEdge.To)
                toAppend = "$CodeRoot";
            else
            {
                toAppend = linkStringProcessor.Process(
                    dict,
                    this,
                    v,
                    parent);
            }

            toAppend = TryConvertToCurrentBaseRelativeLink(toAppend, v);

            if (hideLinkPrefix)
                SourceAppend(ZeroCodeCommon.stringToLinkString(dict, toAppend, true));
            else
                SourceAppend(ZeroCodeCommon.stringToLinkString(dict, toAppend, false));
        }

        void AppendAsNew(IVertex v)
        {
            if (!IsNull(v))
                SourceAppend(ZeroCodeCommon.stringToNewVertexString(dict, v.Value.ToString())); // XXX we are catching newVertices as keywords so...
        }

        void AppendIs(IEdge e, IEdge parent)
        {
            SourceAppend("@$Is");
            AppendDoubleColon();

            AppendAsLink(e.To, null, false);
        }

        void AppendDoubleColon()
        {
            SourceAppend(" :: ");
        }

        private KeywordPlaceholderData GetKeywordPlaceholderData(
            IVertex baseVertex,
            string placeholder)
        {
            if (!keywordPlaceholderCache.TryGetValue(
                baseVertex,
                out Dictionary<string,
                    KeywordPlaceholderData> placeholders))
            {
                placeholders =
                    new Dictionary<string,
                        KeywordPlaceholderData>(
                            StringComparer.Ordinal);
                keywordPlaceholderCache.Add(
                    baseVertex,
                    placeholders);
            }

            if (placeholders.TryGetValue(
                placeholder,
                out KeywordPlaceholderData cached))
                return cached;

            KeywordPlaceholderData found =
                FindKeywordPlaceholderData(
                    baseVertex,
                    placeholder);
            placeholders.Add(placeholder, found);
            return found;
        }

        private static KeywordPlaceholderData
            FindKeywordPlaceholderData(
                IVertex baseVertex,
                string placeholder)
        {
            if (GraphUtil.GetValueAndCompareStrings(
                baseVertex,
                placeholder))
                return new KeywordPlaceholderData
                {
                    PatternVertex = baseVertex
                };

            foreach (IEdge edge in baseVertex.OutEdgesRaw)
            {
                if (GraphUtil.GetValueAndCompareStrings(
                    edge.To,
                    placeholder))
                    return new KeywordPlaceholderData
                    {
                        PatternEdge = edge,
                        PatternVertex = edge.To
                    };

                if (!VertexOperations.IsLink_OldVersion(edge))
                {
                    KeywordPlaceholderData nested =
                        FindKeywordPlaceholderData(
                            edge.To,
                            placeholder);

                    if (nested != null)
                        return nested;
                }
            }

            return null;
        }

        private static IEdge GetMatchedGraphEdge(
            KeywordMatch match,
            IEdge patternEdge,
            IEdge rootGraphEdge,
            int startIndex,
            int endIndex)
        {
            if (patternEdge == null)
                return rootGraphEdge;

            int count = Math.Min(
                match.MatchedEdges.Count,
                match.MatchedKeywordEdges.Count);
            int lastIndex = Math.Min(endIndex, count);

            for (int index = Math.Max(0, startIndex);
                index < lastIndex;
                index++)
                if (ReferenceEquals(
                    match.MatchedKeywordEdges[index],
                    patternEdge))
                    return match.MatchedEdges[index];

            return null;
        }

        IEdge GetKeywordManyRoot(IVertex definition)
        {
            if (keywordManyRootDictionary.TryGetValue(
                definition,
                out KeywordManyRootData cached))
                return cached.RootEdge;

            IEdge rootEdge =
                GetKeywordManyRootRecurrent(
                    new EdgeBase(
                        null,
                        null,
                        definition));
            keywordManyRootDictionary.Add(
                definition,
                new KeywordManyRootData
                {
                    RootEdge = rootEdge
                });
            return rootEdge;
        }

        IEdge GetKeywordManyRootRecurrent(
            IEdge baseEdge)
        {
            if (GraphUtil.ExistQueryOut(baseEdge.To, "$$KeywordManyRoot", null))
                return baseEdge;

            foreach (IEdge e in baseEdge.To.OutEdgesRaw)
            {
                if (!VertexOperations.IsLink_OldVersion(e))
                {
                    IEdge found =
                        GetKeywordManyRootRecurrent(e);

                    if (found != null)
                        return found;
                }
            }

            return null;
        }

        bool AppendImportKeyword(IEdge keywordEdge, bool isDirect, bool isMeta)
        {
            KeywordMatch km = KeywordMatchedSubGraphEdges[keywordEdge];

            IEdge importEdge = null;

            foreach (IEdge e in km.MatchedEdges)
            {
                if (GraphUtil.GetValueAndCompareStrings(e.Meta, "$ImportMeta"))
                    importEdge = e;

                if (GraphUtil.GetValueAndCompareStrings(e.Meta, "$Import"))
                    importEdge = e;

                if (GraphUtil.GetValueAndCompareStrings(e.Meta, "$ImportDirect"))
                    importEdge = e;

                if (GraphUtil.GetValueAndCompareStrings(e.Meta, "$ImportDirectMeta"))
                    importEdge = e;
            }

            IVertex linkVertex = null;

            if (isDirect)
                linkVertex = importEdge.To;
            else
                foreach (IEdge e in km.MatchedEdges)
                    if (e.Meta == importEdge.To)
                        linkVertex = e.To;

            if (linkVertex == null)
                return false;

            string name = null;

            if (!isDirect)
                name = ZeroCodeCommon.stringToNewVertexString(dict, importEdge.To.ToString());

            getLinkStringProcessing_FromRoot glsp = new getLinkStringProcessing_FromRoot();

            string link = dict.CodeGraphLinkPrefix + glsp.Process(dict, this, linkVertex);

            string keyword = km.KeywordDefinition.Value.ToString();


            if (!isDirect)
                keyword = keyword.Replace("(?<name>)", name);

            keyword = keyword.Replace("(?<link>)", link);

            SourceAppend(keyword);

            return false;
        }

        bool AppendKeyword(IEdge keywordEdge, bool isNested, bool ParentKmHasTabAddingOmmit)
        {
            KeywordMatch km = KeywordMatchedSubGraphEdges[keywordEdge];

            if (ParentKmHasTabAddingOmmit)
                km.WasHereTabAddingOmmit = true;

            if (BeenList_Keyword.Contains(keywordEdge))
                return false;

            BeenList_Keyword.Add(keywordEdge);

            // 2025 baby!

            foreach (IEdge matchedEdge in km.MatchedEdges)
                BeenList.Add(matchedEdge);

            //

            bool whatToReturn = true;

            bool shouldDecreaseTabTimes = false;


            if (km.BaseEdge == keywordEdge /*&& isVertexNew(keywordEdge, GetPathFromKeywordMatchAndKeywordEdge(km, keywordEdge, ""))*/)
            {
                bool shouldOmmit = false;
                if (!ParentKmHasTabAddingOmmit &&
                    !km.DoKeywordDefinitionContainCRLF
                    && km.DoKeywordDefinitionContainLocalRoot
                    && !km.DoKeywordDefinitionContainStartInLocalRoot
                    && !km.IsStartInLocalRoot)
                {
                    shouldOmmit = true;
                    km.WasHereTabAddingOmmit = true;
                }

                if (!isNested && !km.IsStartInLocalRoot)
                    AppendNewLineAndTabs();
                else if (km.tabTimesForRootVertex == 0) // WTF??? /*if(!km.IsStartInLocalRoot)*/ // XXX hmmmmmm
                    if (!km.IsStartInLocalRoot && !shouldOmmit) // ?
                    {
                        tabTimes++;
                        shouldDecreaseTabTimes = true;
                    }

                if (km.KeywordDefinition == dict.Import.keywordVertex)
                    return AppendImportKeyword(keywordEdge, false, false);

                if (km.KeywordDefinition == dict.ImportMeta.keywordVertex)
                    return AppendImportKeyword(keywordEdge, false, true);

                if (km.KeywordDefinition == dict.ImportDirect.keywordVertex)
                    return AppendImportKeyword(keywordEdge, true, false);

                if (km.KeywordDefinition == dict.ImportDirectMeta.keywordVertex)
                    return AppendImportKeyword(keywordEdge, true, true);


                IEdge keywordManyRoot =
                    GetKeywordManyRoot(
                        km.KeywordDefinition);


                string sentence = (String)km.KeywordDefinition.Value;

                if (km.newValue != null && km.newValue != "") // if there is ANY:ANY new value
                    SourceAppend("\"" + km.newValue + "\" ");

                if (keywordManyRoot == null)
                {
                    bool zeroMatch;

                    ProcessSingleKeywordSentencePart(km, sentence, false, out zeroMatch, ParentKmHasTabAddingOmmit);

                    IEdge be = km.BaseEdge;

                    string path = GetPathFromKeywordMatchAndKeywordEdge(km, be, null);


                    if (/*zeroMatch&&*/km.DoKeywordDefinitionContainLocalRoot) // WE SHOULD USE THAT ONE
                    { // hack if there are no params but there are local roots
                        // hack EDIT in order to a[b<"3">\] to work hack has been reduced by zeroMatch

                        if (!VertexOperations.IsLink_OldVersion(be))
                            AppendSubVertices(km, be, path);
                    }

                    if (!VertexOperations.IsLink_OldVersion(be)) // XXX 2020
                                   //foreach (IEdge e in ZeroCodeView.Linearize(be.To))
                        foreach (IEdge e in be.To.OutEdgesRaw)
                        {
                            bool inMatched = km.MatchedEdges.Contains(e);
                            bool shouldSkip = ShouldSkipOutboundUnderLinearizedUxBaseEdge(be, e);

                            if (inMatched)
                                continue;

                            if (shouldSkip)
                                continue;

                            int tabTimes_copy = tabTimes;

                            //if(log)
                            //  MinusZero.Instance.Log(0, "AppendKeyword", "BEG " + keywordEdge.Meta.ToString() + " :: " + keywordEdge.To.ToString());

                            ZeroCodeGraph2String_Reccurent(e, tabTimes + 1, be, path); // XXX NEW

                            //if(log)
                            //  MinusZero.Instance.Log(0, "AppendKeyword", "END " + keywordEdge.Meta.ToString() + " :: " + keywordEdge.To.ToString());

                            tabTimes = tabTimes_copy;
                        }

                    if (sentence.Contains("(?<SUB>)"))
                        whatToReturn = false;

                    if (shouldDecreaseTabTimes)
                        tabTimes--;

                }
                else
                {
                    int manyGroupEnd = sentence.IndexOf("*)");

                    int manyGroupStart = sentence.IndexOf("(*"); ;

                    string preManySentence = sentence.Substring(0, manyGroupStart);
                    string manySentenceFirst = sentence.Substring(manyGroupStart + 2, manyGroupEnd - manyGroupStart - 2);
                    string postManySentence = sentence.Substring(manyGroupEnd + 2, sentence.Length - manyGroupEnd - 2);

                    string manySentenceSecond = manySentenceFirst;

                    if (sentence.Contains("(+") && sentence.Contains("+)"))
                    {
                        manySentenceSecond = manySentenceSecond.Substring(0, manySentenceSecond.IndexOf("(+"))
                            + manySentenceSecond.Substring(manySentenceSecond.IndexOf("(+") + 2, manySentenceSecond.IndexOf("+)") - manySentenceSecond.IndexOf("(+") - 2)
                            + manySentenceSecond.Substring(manySentenceSecond.IndexOf("+)") + 2);

                        manySentenceFirst = manySentenceFirst.Substring(0, manySentenceFirst.IndexOf("(+"))
                            + manySentenceFirst.Substring(manySentenceFirst.IndexOf("+)") + 2);
                    }

                    bool wasThereNewLine = false;

                    bool notInterested;

                    wasThereNewLine = ProcessSingleKeywordSentencePart(km, preManySentence, wasThereNewLine, out notInterested, ParentKmHasTabAddingOmmit);

                    wasThereNewLine =
                        ProcessManyKeywordSentencePart(
                            km,
                            manySentenceFirst,
                            manySentenceSecond,
                            keywordManyRoot,
                            wasThereNewLine,
                            ParentKmHasTabAddingOmmit);

                    ProcessSingleKeywordSentencePart(km, postManySentence, wasThereNewLine, out notInterested, ParentKmHasTabAddingOmmit);

                    if (shouldDecreaseTabTimes)
                        tabTimes--;

                }

                if (/*wasNewVertex &&*/ !VertexOperations.IsLink_OldVersion(keywordEdge) /*&& e != km.BaseEdge*/) // 2025.11.09 added for the sake of {}\
                    AppendSubVertices(km, keywordEdge, km.BaseEdgePath);

                return whatToReturn;
            }

            return false;
        }

        string GetPathFromKeywordMatchAndKeywordEdge(KeywordMatch km, IEdge e, string path)
        {
            string suffix = "";

            if (path != null)
                suffix = "\\";

            if (e.To == km.BaseEdge.To)
                return km.BaseEdgePath + suffix + path;

            foreach (IEdge ee in e.From.InEdgesRaw)
            {
                string ret = null;

                if (!VertexOperations.IsLink_OldVersion(ee))
                    ret = GetPathFromKeywordMatchAndKeywordEdge(km, ee, GraphUtil.GetIdentyfyingQuerySubString_MetaMode(dict, e) + suffix + path);

                if (ret != null)
                    return ret;
            }

            return null;

        }

        static bool BaseEdgeOutboundMetaAllowedForLinearizedUx(string metaValue)
        {
            if (metaValue == null)
                return false;
            return GeneralUtil.CompareStrings(metaValue, "$Is")
                || GeneralUtil.CompareStrings(metaValue, "From")
                || GeneralUtil.CompareStrings(metaValue, "Meta")
                || GeneralUtil.CompareStrings(metaValue, "To")
                || GeneralUtil.CompareStrings(metaValue, "BackgroundColor");
        }

        /// <summary>
        /// Under UX Item with FormalTextLanguageProcessing → LinearizedManyLines, only serialize structural
        /// BaseEdge children in VertexAndManyLines; skip Next / keyword / code-flow edges (they belong to nested linearized text).
        /// </summary>
        /// 
        // this is some crazy shit. ItemHasFormalTextLanguageProcessingLinearizedManyLines(baseEdge.From is not working as there has been codeprocesing model change
        // this needs to be refactored BUT lets first hit this problem once again
        bool ShouldSkipOutboundUnderLinearizedUxBaseEdge(IEdge baseEdge, IEdge childOutboundEdge)
        {
            if (baseEdge == null || childOutboundEdge == null)
                return false;
            if (!GeneralUtil.CompareStrings(baseEdge.Meta, "BaseEdge"))
                return false;
            string m = childOutboundEdge.Meta != null && childOutboundEdge.Meta.Value != null
                ? childOutboundEdge.Meta.Value.ToString()
                : null;
            bool allow = BaseEdgeOutboundMetaAllowedForLinearizedUx(m);

            return !allow;
        }


        private bool ProcessSingleKeywordSentencePart(KeywordMatch km, string sentence, bool wasThereNewLine, out bool zeroMatch, bool ParentKmHasTabAddingOmmit)
        {
            zeroMatch = false;

            // find matches
            Regex rgx = KeywordSentencePlaceholderRegex;

            int prevPos = 0;

            //bool wasThereNewLine = false;

            MatchCollection matchCollection = rgx.Matches(sentence);

            if (matchCollection.Count == 0)
                zeroMatch = true;

            foreach (Match match in matchCollection)
                if (match.Value == "(?<SUB>)")
                {
                    //

                    string part = sentence.Substring(prevPos, match.Index - prevPos);

                    prevPos = match.Index + match.Length;

                    //

                    if (wasThereNewLine)
                        SourceAppend(dict.LineContinuationPrefix + part);
                    else
                        SourceAppend(part);

                    wasThereNewLine = AppendSubVertices(km, km.BaseEdge, km.BaseEdgePath);
                }
                else
                {
                    KeywordPlaceholderData placeholder =
                        GetKeywordPlaceholderData(
                            km.KeywordDefinition,
                            match.Value);
                    IVertex keywordSubVertex =
                        placeholder?.PatternVertex;
                    IEdge e = GetMatchedGraphEdge(
                        km,
                        placeholder?.PatternEdge,
                        km.BaseEdge,
                        0,
                        km.MatchedEdges.Count);

                    if (e != null &&
                        VertexOperations.IsLink_OldVersion(e))
                        BeenList.Add(e);

                    ProcessSentencePart(km, sentence, ref prevPos, ref wasThereNewLine, match, e, ParentKmHasTabAddingOmmit, keywordSubVertex);
                }

            if (wasThereNewLine)
                SourceAppend(dict.LineContinuationPrefix + sentence.Substring(prevPos));
            else
                SourceAppend(sentence.Substring(prevPos));

            return wasThereNewLine;
        }

        private bool ProcessManyKeywordSentencePart(
            KeywordMatch km,
            string sentenceFirst,
            string sentenceSecond,
            IEdge keywordManyRoot,
            bool wasThereNewLine,
            bool ParentKmHasTabAddingOmmit)
        {
            bool isFirst = true;
            string sentence;
            int matchedPairCount = Math.Min(
                km.MatchedEdges.Count,
                km.MatchedKeywordEdges.Count);

            for (int rootMatchIndex = 0;
                rootMatchIndex < matchedPairCount;
                rootMatchIndex++)
            {
                if (!ReferenceEquals(
                    km.MatchedKeywordEdges[rootMatchIndex],
                    keywordManyRoot))
                    continue;

                int nextRootMatchIndex =
                    rootMatchIndex + 1;

                while (nextRootMatchIndex <
                    matchedPairCount &&
                    !ReferenceEquals(
                        km.MatchedKeywordEdges[
                            nextRootMatchIndex],
                        keywordManyRoot))
                    nextRootMatchIndex++;

                IEdge graphManyRoot =
                    km.MatchedEdges[rootMatchIndex];

                if (isFirst)
                {
                    sentence = sentenceFirst;
                    isFirst = false;
                }
                else
                    sentence = sentenceSecond;

                int prevPos = 0;

                foreach (Match match in
                    KeywordSentencePlaceholderRegex.Matches(
                        sentence))
                {
                    KeywordPlaceholderData placeholder =
                        GetKeywordPlaceholderData(
                            keywordManyRoot.To,
                            match.Value);
                    IVertex keywordSubVertex =
                        placeholder?.PatternVertex;
                    IEdge edge = GetMatchedGraphEdge(
                        km,
                        placeholder?.PatternEdge,
                        graphManyRoot,
                        rootMatchIndex,
                        nextRootMatchIndex);

                    if (VertexOperations.IsLink_OldVersion(
                        graphManyRoot))
                        BeenList.Add(graphManyRoot);

                    ProcessSentencePart(
                        km,
                        sentence,
                        ref prevPos,
                        ref wasThereNewLine,
                        match,
                        edge,
                        ParentKmHasTabAddingOmmit,
                        keywordSubVertex);
                }

                SourceAppend(sentence.Substring(prevPos));
                rootMatchIndex = nextRootMatchIndex - 1;
            }

            return wasThereNewLine;
        }

        private void ProcessSentencePart(KeywordMatch km, string sentence, ref int prevPos, ref bool wasThereNewLine, Match match, IEdge e, bool ParentKmHasTabAddingOmmit, IVertex keywordSubVertex)
        {
            //

            string part = sentence.Substring(prevPos, match.Index - prevPos);

            prevPos = match.Index + match.Length;

            //

            if (wasThereNewLine)
                SourceAppend(dict.LineContinuationPrefix + part);
            else
                SourceAppend(part);

            wasThereNewLine = false;

            bool edgeCovered = false;

            //if (match.Value.Contains("(?<")) // do not need all that ?A and ?V
            if (e != km.BaseEdge)
                if (KeywordMatchedSubGraphEdges.ContainsKey(e)
                    && KeywordMatchedSubGraphEdges[e].BaseEdge == e)
                {
                    AppendKeyword(e, true, ParentKmHasTabAddingOmmit);

                    edgeCovered = true;
                }

            if (!edgeCovered)
            {
                string path = GetPathFromKeywordMatchAndKeywordEdge(km, e, null);

                bool wasNewVertex = true; // for empty

                if (!emptyKeywordVertexList.Contains(km.KeywordDefinition))
                    wasNewVertex = AppendVertex(e, path, false, false, false, keywordSubVertex); // non emptyKeword (standard)
                else
                {
                    string rawValue = e.To.Value.ToString();
                    string emitted = ZeroCodeCommon.stringToPossiblyEscapedString(dict, rawValue);

                    bool keywordSubstring = false;

                    if (rawValue.Length > 0
                        && dict != null
                        && dict.allKeywordsSubstringsDictionary != null)
                    {
                        keywordSubstring = ZeroCodeCommon.testIfIsKeywordSubstring(
                            0,
                            rawValue,
                            dict.allKeywordsSubstringsDictionary,
                            null);
                    }

                    bool alreadyEscaped =
                        emitted.Length > 0
                        && dict != null
                        && emitted[0] == dict.EscapedSequencePrefix;

                    if (keywordSubstring && !alreadyEscaped)
                        emitted = ZeroCodeCommon.surroundWithEscape(dict, emitted);

                    SourceAppend(emitted); // emptyKeyword handling
                }

                //if (wasNewVertex && !VertexOperations.IsLink(e) /*&& e != km.BaseEdge*/) // 2025.11.09 and now wasNewVertex condition removed
                //and also whole block below is removed as we have it in the AppendKeyword in about 966
                //       if (/*wasNewVertex &&*/ !VertexOperations.IsLink(e) /*&& e != km.BaseEdge*/)
                //     wasThereNewLine = AppendSubVertices(km, e, path);
            }
        }

        private bool AppendSubVertices(KeywordMatch km, IEdge baseEdge, string basePath)
        {
            bool wasThereNewLine = false;

            bool wasFirstNewLine = false;

            foreach (IEdge e in baseEdge.To.OutEdgesRaw)
            {
                if (km.BaseEdge != baseEdge && !km.MatchedEdges.Contains(e))
                {
                    bool shouldSkip = ShouldSkipOutboundUnderLinearizedUxBaseEdge(baseEdge, e);

                    if (shouldSkip)
                    {
                        continue;
                    }

                    if (KeywordMatchedSubGraphEdges.ContainsKey(e))
                    { // XXX do not quite know what I'm doing, but this is for this below to work :/
                        //	"10"
                        //      <$Is::String >    
                        //   A = @10
                        KeywordMatch km_for_e = KeywordMatchedSubGraphEdges[e];

                        if (wasFirstNewLine == false && km_for_e.IsStartInLocalRoot == false) //  && km_for_e.IsStartInLocalRoot==false XXX
                        {
                            tabTimes++;
                            wasFirstNewLine = true;
                            wasThereNewLine = true;
                        }
                    }
                    AppendEdge(e, null, basePath + "\\" + GraphUtil.GetIdentyfyingQuerySubString_MetaMode(dict, e), km.WasHereTabAddingOmmit);
                }
                if (km.DoKeywordDefinitionContainLocalRoot && km.MatchedEdges.Contains(e) && KeywordMatchedSubGraphEdges[e] != km)
                {
                    bool shouldSkip = ShouldSkipOutboundUnderLinearizedUxBaseEdge(baseEdge, e);

                    if (shouldSkip)
                    {
                        continue;
                    }

                    AppendEdge(e, null, basePath + "\\" + GraphUtil.GetIdentyfyingQuerySubString_MetaMode(dict, e), km.WasHereTabAddingOmmit);
                }

            }

            if (wasFirstNewLine)
            {
                tabTimes--;
                AppendNewLineAndTabs();
            }

            return wasThereNewLine;
        }

        bool ShouldAppendKeywordHere(IEdge e, string path)
        {
            if (KeywordMatchedSubGraphEdges.ContainsKey(e)
                && KeywordMatchedSubGraphEdges[e].BaseEdgePath == path)
                return true;

            if (VertexOperations.IsLink_OldVersion(e)) // XXX should work
                return false; // 20260413. that was oposite but ...should be that way obviously. now lets check what it breakes (needed for BaseEdge g2t bug)

            if (SubGraphVerticesDictionary.ContainsKey(e.To) && SubGraphVerticesDictionary[e.To].LinkString == path)
                return true;
            else
                return false;
        }

        bool ommitOnce_AppendEdge_Meta = false;

        bool AppendEdge(IEdge e, IEdge parent, string path, bool ParentKmHasTabAddingOmmit)
        {
            if (!ZeroCodeUtil.FilterEdgeForGraph2TextProcessing(e))
                return false;

            if (KeywordMatchedSubGraphEdges.ContainsKey(e))
            {
                if (ShouldAppendKeywordHere(e, path) || e.Meta.Value.ToString() == "NextExpression")
                    return AppendKeyword(e, false, ParentKmHasTabAddingOmmit);
                else
                    if (KeywordMatchedSubGraphEdges[e].BaseEdge.To != e.To) // :O)
                    {
                        return true; // ?????????????????????? or true?
                    }
            }

            if (AppendNewLines_onlyRemember(e))
                return false;

            AppendNewLineAndTabs();

            bool prefixAppended = false;

            if (!IsNullOrEmpty(e.Meta))
            {
                if (ommitOnce_AppendEdge_Meta)
                {
                    ommitOnce_AppendEdge_Meta = false;
                }
                else
                {
                    AppendPrefix();

                    prefixAppended = true;

                    //AppendAsLink(e.Meta, parent, true);

                    AppendAsLink(e.Meta, parent, false); // XXX we want cvtq linx in <> with @

                    AppendDoubleColon();
                }
            }

            //return AppendVertex(e, path, prefixAppended, true, true);
            return AppendVertex(e, path, prefixAppended, true, false, null); // XXX we want cvtq linx in <> with @
        }

        private bool AppendVertex(IEdge e, string path, bool prefixAppended, bool appendSuffix, bool hideLinkPrefix, IVertex keywordSubVertex)
        {
            bool forceNewVertex = false;

            if (keywordSubVertex != null && GraphUtil.ExistQueryOut(keywordSubVertex, "$$ForceNewVertex", null))
                forceNewVertex = true;

            if (VertexOperations.IsLink_OldVersion(e) && !forceNewVertex)
            {
                AppendAsLink(e.To, null, hideLinkPrefix);

                if (appendSuffix)
                    AppendSuffix();

                return false;
            }
            else
            {
                bool vertexIsNew = isVertexNew(e, path);

                if (vertexIsNew || forceNewVertex)
                {
                    AppendAsNew(e.To);

                    if (appendSuffix && prefixAppended)
                        AppendSuffix();

                    return true;
                }
                else
                {
                    if (!prefixAppended && appendSuffix)
                        AppendPrefix();

                    AppendAsLink(e.To, null, hideLinkPrefix);

                    if (appendSuffix)
                        AppendSuffix();

                    return false;
                }
            }
        }

        bool ommitOnce_checkIfSubGraphVerticesDictionaryContainsVertex = false;

        private bool isVertexNew(IEdge e, string path)
        {
            if (ommitOnce_checkIfSubGraphVerticesDictionaryContainsVertex)
            {
                ommitOnce_checkIfSubGraphVerticesDictionaryContainsVertex = false;

                return true;
            }
            else
                if (!SubGraphVerticesDictionary.ContainsKey(e.To))
                {
                    return false; // is it possible? YES
                }

            VertexData eVertexData = SubGraphVerticesDictionary[e.To];

            if (eVertexData.LinkString == "") // root
            {
                return true;
            }

            if (!eVertexData.VertexHasBeenAppendedAsNew && shouldUseCurrentPathForFirstVertexAppend)
            {
                if (path != null)
                {
                    // SubGraphVerticesDictionary may already hold a relative link (e.g. "\Item:"). Do not
                    // replace it with a non-relative path (e.g. "Item:") from a later traversal — same
                    // IVertex ref would then emit @\Item: first and @Item: later (getLinkString fallback).
                    bool existingRelative = eVertexData.LinkString.Length > 0 && eVertexData.LinkString[0] == '\\';
                    bool pathRelative = path.Length > 0 && path[0] == '\\';
                    if (!existingRelative || pathRelative)
                        eVertexData.LinkString = path;
                }

                eVertexData.VertexHasBeenAppendedAsNew = true;

                return true;
            }

            if ((path == null || eVertexData.LinkString == path) && !eVertexData.VertexHasBeenAppendedAsNew)
            {
                eVertexData.VertexHasBeenAppendedAsNew = true;

                return true;
            }

            return false;
        }

        public static bool IsNull(IVertex v)
        {
            if (v == null)
                return true;

            if (v.Value == null)
                return true;

            return false;
        }

        public static bool IsNullOrEmpty(IVertex v)
        {
            if (v == null)
                return true;

            if (v.Value == null)
                return true;

            if (GeneralUtil.CompareStrings(v.Value, "$Empty"))
                return true;

            return false;
        }

        bool ShallProcess(IEdge e)
        {
            if (GeneralUtil.CompareStrings(e.Meta.Value, "$NewLine")) // ?
                return false;

            /*if (GeneralUtil.CompareStrings(e.Meta.Value, "$Import"))
                return false;

            if (GeneralUtil.CompareStrings(e.Meta.Value, "$ImportMeta"))
                return false;

            if (e.Meta.Get(false, @"$Is:$Import") != null)
                return false;

            if (e.Meta.Get(false, @"$Is:$ImportMeta") != null)
                return false;*/

            return true;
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

            bool isManyRoot =
                GraphUtil.ExistQueryOut(
                    keywordEdge.To,
                    "$$KeywordManyRoot",
                    null);
            bool isLocalRoot =
                GraphUtil.ExistQueryOut(
                    keywordEdge.To,
                    "$$LocalRoot",
                    null);

            object metaQuery = null;

            if (IsLastKeywordMeta(keywordEdge.Meta))
                metaQuery = expectedLastMeta?.Value;
            else if (!IsAnyKeywordMeta(keywordEdge.Meta))
                metaQuery = keywordEdge.Meta?.Value;

            object toQuery =
                IsKeywordVertexWildcard(keywordEdge.To)
                    ? null
                    : keywordEdge.To?.Value;

            EdgeQueryResult searchResults =
                GraphUtil.GetQueryOutResult(
                    parentToCheck,
                    metaQuery,
                    toQuery);
            bool matchedAny = false;

            for (int resultIndex = 0;
                resultIndex < searchResults.Count;
                resultIndex++)
            {
                IEdge searchResult =
                    searchResults[resultIndex];

                if (currentMatchGraphEdgeList.Contains(
                    searchResult))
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

        List<IEdge> currentMatchGraphEdgeList;
        List<IEdge> currentMatchKeywordEdgeList;

        private static bool KeywordEdgeMatchesGraphEdge(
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
                        graphEdge.Meta,
                        expectedLastMeta))
                    return false;
            }
            else if (!IsAnyKeywordMeta(keywordEdge.Meta) &&
                !ReferenceEquals(
                    graphEdge.Meta,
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

        private static bool KeywordEdgeUsesLinkTarget(
            IEdge keywordEdge,
            IEdge graphEdge)
        {
            if (IsAnyKeywordMeta(keywordEdge.Meta) ||
                IsLastKeywordMeta(keywordEdge.Meta))
                return VertexOperations.IsLink_OldVersion(
                    graphEdge);

            return VertexOperations.IsLink_OldVersion(
                keywordEdge);
        }

        private void AddCurrentKeywordMatch(
            IEdge keywordEdge,
            IEdge graphEdge)
        {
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

            currentMatchGraphEdgeList.RemoveRange(
                checkpoint,
                removeCount);
            currentMatchKeywordEdgeList.RemoveRange(
                checkpoint,
                removeCount);
        }

        public IList<IEdge> MatchGraphs(IEdge edgeToCheck, IVertex keywordToCompare, out string newValueString)
        {
            newValueString = null;

            currentMatchGraphEdgeList = new List<IEdge>();
            currentMatchKeywordEdgeList =
                new List<IEdge>();

            IEdge firstKeywordEdge =
                GetFirstStructuralKeywordEdge(
                    keywordToCompare);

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
                    edgeToCheck.From,
                    keywordEdge,
                    expectedLastMeta))
                    return null;
            }

            return currentMatchGraphEdgeList;
        }

        public int getNumberOfOccurances(string baseString, char subString)
        {
            int n = 0;
            int count = 0;

            while ((n = baseString.IndexOf(subString, n)) != -1)
            {
                n++;
                count++;
            }

            return count;
        }

        public void CheckVertexIfItMachesAnyKeywordGraphs(IEdge edgeToCheck, string path, IEdge edgeToCheck_parent)
        {
            bool found = false;

            if (edgeToCheck.Meta != null &&
                keywordDefinitionsByFirstMeta.TryGetValue(
                    edgeToCheck.Meta,
                    out List<IVertex> keywordDefinitions))
            {
                foreach (IVertex keywordTo in
                    keywordDefinitions)
                {
                    if (CheckMatchForKeywordAndAddKeywordMatchIfThereIsMatch(edgeToCheck, path, edgeToCheck_parent, keywordTo))
                        found = true;
                }
                //break; // future possible optimisation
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
                        anyMetaKeywordDefinitionsByIsTarget.TryGetValue(
                            isEdge.To,
                            out List<IVertex>
                                anyMetaKeywordDefinitions))
                    {
                        foreach (IVertex keywordTo in
                            anyMetaKeywordDefinitions)
                        {
                            CheckMatchForKeywordAndAddKeywordMatchIfThereIsMatch(edgeToCheck, path, edgeToCheck_parent, keywordTo);
                        }
                        //if (CheckMatchForKeywordAndAddKeywordMatchIfThereIsMatch(edgeToCheck, path, edgeToCheck_parent, keywordTo))
                        //break; // future possible optimisation
                    }
                }
            }

            //foreach (IEdge keyword in FormalTextLanguage.GetAll(false, @"Keywords:\$Keyword:"))
            //  if (!newVertexKeywordVertexList.Contains(keyword.To))
            //    CheckMatchForKeywordAndAddKeywordMatchIfThereIsMatch(edgeToCheck, path, edgeToCheck_parent, keyword.To) ;
        }

        private bool CheckMatchForKeywordAndAddKeywordMatchIfThereIsMatch(IEdge edgeToCheck, string path, IEdge edgeToCheck_parent, IVertex keywordVertex)
        {
            if (newVertexKeywordVertexList.Contains(keywordVertex))
                return false;

            bool thereWasMatch = false;

            string newValueKeyword;

            IList<IEdge> matchedEdges = MatchGraphs(edgeToCheck, keywordVertex, out newValueKeyword);

            if (matchedEdges != null && matchedEdges.Count > 0)
            {
                thereWasMatch = true;

                KeywordMatch match = new KeywordMatch(keywordVertex, this);

                if (newValueKeyword != null)
                    match.newValue = newValueKeyword;

                match.BaseEdge = edgeToCheck;
                match.BaseEdgePath = path;

                match.BaseEdgePathLength = getNumberOfOccurances(match.BaseEdgePath, '\\');

                if (!GraphUtil.GetValueAndCompareStrings(edgeToCheck.Meta, "$Empty") && match.DoKeywordDefinitionContainStartInLocalRoot)
                    match.IsStartInLocalRoot = true; // XXX this is done for "a"\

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

                    if (KeywordMatchedSubGraphEdges.ContainsKey(e))
                    {
                        if (match.BaseEdge.To == e.To)
                        {
                            KeywordMatch oldMatch = KeywordMatchedSubGraphEdges[e];

                            if (oldMatch.BaseEdge == match.BaseEdge)
                            {
                                if (match.BaseEdgePathLength < oldMatch.BaseEdgePathLength) // not sure if it can happen, but just in case (some strange graph struct?)
                                {
                                    oldMatch.BaseEdgePath = match.BaseEdgePath;
                                    oldMatch.BaseEdgePathLength = match.BaseEdgePathLength;
                                }
                            }
                            else
                            {
                                KeywordMatchedSubGraphEdges.Remove(e);
                                KeywordMatchedSubGraphEdges.Add(e, match);
                            }
                        }
                    }
                    else
                        KeywordMatchedSubGraphEdges.Add(e, match);
                }
            }
            return thereWasMatch;
        }

        public void GetLinksForSubGraphVertices_BaseEdge()
        {
            IEdge ee = BaseEdge;

            BeenList.Add(ee);

            SubGraphVerticesDictionary.Add(ee.To, new VertexData("", 0));
        }

        public void GetLinksForSubGraphVertices_subVertexes(IEdge e, string path, int nestedLevel)
        {
            BeenList.Add(e);

            string suffix = "";

            if (path != null)
                suffix = "\\";

            foreach (IEdge ee in e.To.OutEdgesRaw)
                if (!VertexOperations.IsLink_OldVersion(ee))
                {
                    string LinkString = path + suffix + GraphUtil.GetIdentyfyingQuerySubString_MetaMode(dict, ee);

                    bool beenThereButNeedToReEnter = false;

                    if (SubGraphVerticesDictionary.ContainsKey(ee.To))
                    {
                        VertexData l = SubGraphVerticesDictionary[ee.To];

                        if (nestedLevel < l.NestedLevel)
                        {
                            VertexData vd = SubGraphVerticesDictionary[ee.To];

                            vd.LinkString = LinkString;
                            vd.NestedLevel = nestedLevel;

                            beenThereButNeedToReEnter = true;
                        }
                    }
                    else
                    {
                        SubGraphVerticesDictionary.Add(ee.To, new VertexData(LinkString, nestedLevel));
                    }

                    if (beenThereButNeedToReEnter || !BeenList.Contains(ee))
                        GetLinksForSubGraphVertices_subVertexes(ee, LinkString, nestedLevel + 1);
                }
        }

        public void MatchKeywords(IEdge e, string path, bool executeOnRootEdge)
        {
            BeenList.Add(e);

            string suffix = "";

            if (path != null)
                suffix = "\\";

            if (executeOnRootEdge)
                MatchKeywords_inner(e, path, suffix, e);

            foreach (IEdge ee in e.To.OutEdgesRaw)
                MatchKeywords_inner(e, path, suffix, ee);
        }

        private void MatchKeywords_inner(IEdge e, string path, string suffix, IEdge ee)
        {
            string LinkString = path + suffix + GraphUtil.GetIdentyfyingQuerySubString_MetaMode(dict, ee);

            CheckVertexIfItMachesAnyKeywordGraphs(ee, LinkString, e);

            if (!BeenList.Contains(ee) && !VertexOperations.IsLink_OldVersion(ee))
                MatchKeywords(ee, LinkString, false);
        }

        void AppendPrefix()
        {
            SourceAppend(dict.CodeGraphVertexPrefix);
        }

        void AppendSuffix()
        {
            SourceAppend(dict.CodeGraphVertexSuffix);
        }

        int levelCorrection = 0;

        // bool log = true;

        bool ommitOnce_baseEdgePath = false;

        void ZeroCodeGraph2String_Reccurent(IEdge baseEdge, int level, IEdge parent, string path)
        {
            //if (log)
            //  m0.MinusZero.Instance.Log(1, level, "ZeroCodeGraph2String_Reccurent", baseEdge.Meta.ToString() + "::" + baseEdge.To.ToString());

            bool inBeen = BeenList.Contains(baseEdge);

            if (inBeen /*&& baseEdge.Meta.Value.ToString() != "NextExpression"*/)
            {
                // Matched keyword edges are added to BeenList before their To children are walked.
                // $NewLine hung under a matched leaf (e.g. Expression:OK) would otherwise be skipped.
                // A blank line after a call hangs on the last argument, deeper than that leaf,
                // so the same scan also re-enters matched children that are already in BeenList.
                if (newLineDescentVisitedEdges.Contains(baseEdge))
                    return;

                newLineDescentVisitedEdges.Add(baseEdge);

                if (baseEdge.To != null && !VertexOperations.IsLink_OldVersion(baseEdge))
                {
                    foreach (IEdge childEdge in baseEdge.To.OutEdgesRaw.ToList())
                    {
                        if (IsNewLineEdge(childEdge))
                        {
                            ZeroCodeGraph2String_Reccurent(childEdge, level, baseEdge, path);
                            continue;
                        }

                        if (!BeenList.Contains(childEdge))
                            continue;

                        if (VertexOperations.IsLink_OldVersion(childEdge))
                            continue;

                        ZeroCodeGraph2String_Reccurent(childEdge, level, baseEdge, path);
                    }
                }

                return;
            }

            if (!ZeroCodeUtil.FilterEdgeForGraph2TextProcessing(baseEdge))
            {
                return;
            }

            tabTimes = level;

            AppendNewLines(baseEdge);

            if (!ShallProcess(baseEdge))
            {
                return;
            }

            if (ommitOnce_baseEdgePath)
            {
                path = "";
                ommitOnce_baseEdgePath = false;
            }
            else
            {
                // MatchKeywords treats a non-null empty path as a real parent and prefixes "\\".
                // VertexAndManyLines must do the same, otherwise a keyword under an empty vertex
                // (for example a = "kot" inside if) is stored as "\\" and rendered as "".
                // Other representations keep the 2025.02.06 rule. EdgeAndManyLines forces the
                // root path to "" via ommitOnce_baseEdgePath while its matcher still prefixes the
                // real root query, so a blanket "path != null" would change that text without aligning it.
                bool emptyPathKeepsSeparator = shouldUseCurrentPathForFirstVertexAppend && path == "";

                if (path != null && (path != "" || emptyPathKeepsSeparator))
                    path = path + "\\" + GraphUtil.GetIdentyfyingQuerySubString_MetaMode(dict, baseEdge);
                else
                    path = GraphUtil.GetIdentyfyingQuerySubString_MetaMode(dict, baseEdge);
            }

            if (GeneralUtil.CompareStrings(baseEdge.Meta, "$Is") && baseEdge.To == parent.Meta && !KeywordMatchedSubGraphEdges.ContainsKey(baseEdge))
            {
                AppendNewLineAndTabs();

                AppendPrefix();
                    AppendIs(baseEdge, parent);
                AppendSuffix();

                BeenList.Add(baseEdge);
                return;
            }

            bool been = false;

            bool isLink = VertexOperations.IsLink_OldVersion(baseEdge);

            //if (BeenList.Contains(baseEdge)&&!isLink)
            //   been = true;     /?????????  

            KeywordMatch thisKm = null;

            if (KeywordMatchedSubGraphEdges.ContainsKey(baseEdge))
                if (ShouldAppendKeywordHere(baseEdge, path))
                {
                    thisKm = KeywordMatchedSubGraphEdges[baseEdge];
                    thisKm.tabTimesForRootVertex = level;
                }

            bool appendAsNew = AppendEdge(baseEdge, parent, path, false);

            if (!appendAsNew)
                isLink = true;

            //if (!isLink)
            BeenList.Add(baseEdge);

            if (baseEdge == BaseEdge)
                been = false; // hack

            if (/*appendAsNew && !been &&*/ !isLink)
                foreach (IEdge e in baseEdge.To.OutEdgesRaw)
                //foreach (IEdge e in ZeroCodeView.Linearize(baseEdge.To))
                {
                    bool shouldSkip = ShouldSkipOutboundUnderLinearizedUxBaseEdge(baseEdge, e);

                    if (shouldSkip)
                        continue;

                    int newLevel = level + 1;

                    if (KeywordMatchedSubGraphEdges.ContainsKey(e))
                    {
                        KeywordMatch localKm = KeywordMatchedSubGraphEdges[e];

                        if (localKm.IsStartInLocalRoot)
                        {
                            if (thisKm != null)
                                newLevel = thisKm.tabTimesForRootVertex;
                            else
                                newLevel = level; // XXX :) should work level should be preserved at the km level                                
                        }
                    }

                    ZeroCodeGraph2String_Reccurent(e, newLevel, baseEdge, path);
                }
        }

        public void prepareBaseEdge(IEdge _graphBaseEdge)
        {
            IVertex v = ZeroCodeView.NextBasedExecutionForm_to_LinearExecutionForm_ProcessGraph(_graphBaseEdge.To);

            BaseEdge = new EasyEdge(_graphBaseEdge.From, _graphBaseEdge.Meta, v); // this is some crazy hybrid. this is non consistent and might not work!

            //BaseEdge = _graphBaseEdge;
        }

        public void prepareBaseEdge_EdgeAndManyLines(IEdge _graphBaseEdge)
        {
            IVertex linearized = ZeroCodeView.NextBasedExecutionForm_to_LinearExecutionForm_ProcessGraph(_graphBaseEdge.To);

            IVertex startingVertex = MinusZero.Instance.CreateTempVertex();

            IVertex startingvertex2 = startingVertex.AddVertex(null, "START"); // beg

            startingvertex2.AddEdge(_graphBaseEdge.Meta, linearized);

            BaseEdge = new EasyEdge(_graphBaseEdge.From, null, startingVertex);
        }

        public string Process_EdgeAndManyLines(IEdge _graphBaseEdge)
        {
            string txt = Process_EdgeAndManyLines_Inner(_graphBaseEdge);

            MultiLineString multiLineString = new MultiLineString(txt);

            if (multiLineString.NumberOfLines < 2)
                return "";

            multiLineString.RemoveLeftTab_TwoTimes();

            return multiLineString.ToString(3, multiLineString.NumberOfLines);
        }

        public string Process_EdgeAndManyLines_Inner(IEdge _graphBaseEdge)
        {
            shouldUseCurrentPathForFirstVertexAppend = false;
            ommitOnce_AppendNewLineAndTabs = true;
            ommitOnce_baseEdgePath = true;

            //

            prepareBaseEdge_EdgeAndManyLines(_graphBaseEdge);

            BeenList = new HashSet<IEdge>();
            BeenList_Keyword = new HashSet<IEdge>();
            newLinesBeenList = new HashSet<IEdge>();
            newLineDescentVisitedEdges = new HashSet<IEdge>();

            Source = new StringBuilder();
            Imports = new Dictionary<IVertex, IList<IVertex>>();
            VerticesDictionary = new Dictionary<IVertex, VertexData>();
            SubGraphVerticesDictionary = new Dictionary<IVertex, VertexData>();
            KeywordMatchedSubGraphEdges = new Dictionary<IEdge, KeywordMatch>();

            DoKeywordDefinitionContainLocalRoot_Dictionary = new Dictionary<IVertex, bool>();
            DoKeywordDefinitionContainStartInLocalRoot_Dictionary = new Dictionary<IVertex, bool>();
            keywordManyRootDictionary = new Dictionary<IVertex, KeywordManyRootData>();

            //             

            GetLinksForSubGraphVertices_BaseEdge();
            GetLinksForSubGraphVertices_subVertexes(BaseEdge, null, 0);

            BeenList.Clear();

            MatchKeywords(BaseEdge, null, true);

            BeenList.Clear();

            //

            ImportImports(GraphUtil.GetQueryOutFirst(FormalTextLanguage, "DefaultImports", null));
            ImportImports(BaseEdge.To);

            ZeroCodeGraph2String_Reccurent(BaseEdge, 0, new EasyEdge(null, null, BaseEdge.From), null);

            //ZeroCodeGraph2String_Reccurent(BaseEdge, 0, BaseEdge, null);

            return Source.Replace("@START\\", "@").ToString();
            //return Source.ToString();
        }

        public string Process_EdgeOneLine(IEdge _graphBaseEdge)
        {
            string txt = Process_EdgeAndManyLines(_graphBaseEdge);

            MultiLineString multiLineString = new MultiLineString(txt);

            if (multiLineString.NumberOfLines < 1)
                return "";

            return multiLineString.ToString(1, 1);
        }

        public void prepareBaseEdge_LinearizedManyLines(IEdge _graphBaseEdge)
        {
            IVertex startingVertex = MinusZero.Instance.CreateTempVertex();

            startingVertex.AddEdge(null, _graphBaseEdge.To);

            IVertex v = ZeroCodeView.NextBasedExecutionForm_to_LinearExecutionForm_ProcessGraph(startingVertex);

            IVertex articifialParent = MinusZero.Instance.CreateTempVertex();

            articifialParent.AddEdge(null, v);

            v.Value = "START";

            BaseEdge = new EasyEdge(_graphBaseEdge.From, null, articifialParent);
        }

        public string Process_LinearizedManyLines(IEdge _graphBaseEdge)
        {
            string txt = Process_LinearizedManyLines_Inner(_graphBaseEdge);

            MultiLineString multiLineString = new MultiLineString(txt);

            if (multiLineString.NumberOfLines < 2)
                return "";

            multiLineString.RemoveLeftTab();

            return multiLineString.ToString(2, multiLineString.NumberOfLines);
        }

        public string Process_LinearizedManyLines_Inner(IEdge _graphBaseEdge)
        {
            shouldUseCurrentPathForFirstVertexAppend = false;
            ommitOnce_AppendNewLineAndTabs = true;

            //

            prepareBaseEdge_LinearizedManyLines(_graphBaseEdge);

            BeenList = new HashSet<IEdge>();
            BeenList_Keyword = new HashSet<IEdge>();
            newLinesBeenList = new HashSet<IEdge>();
            newLineDescentVisitedEdges = new HashSet<IEdge>();

            Source = new StringBuilder();
            Imports = new Dictionary<IVertex, IList<IVertex>>();
            VerticesDictionary = new Dictionary<IVertex, VertexData>();
            SubGraphVerticesDictionary = new Dictionary<IVertex, VertexData>();
            KeywordMatchedSubGraphEdges = new Dictionary<IEdge, KeywordMatch>();

            DoKeywordDefinitionContainLocalRoot_Dictionary = new Dictionary<IVertex, bool>();
            DoKeywordDefinitionContainStartInLocalRoot_Dictionary = new Dictionary<IVertex, bool>();
            keywordManyRootDictionary = new Dictionary<IVertex, KeywordManyRootData>();

            //             

            GetLinksForSubGraphVertices_subVertexes(BaseEdge, null, 0);

            BeenList.Clear();

            MatchKeywords(BaseEdge, null, false);

            BeenList.Clear();

            //

            BeenList.Add(BaseEdge);

            //

            ImportImports(GraphUtil.GetQueryOutFirst(FormalTextLanguage, "DefaultImports", null));
            ImportImports(BaseEdge.To);

            foreach (IEdge e in BaseEdge.To.OutEdgesRaw)
                ZeroCodeGraph2String_Reccurent(e, 0, BaseEdge, null);

            return Source.Replace("@START\\", "@\\").ToString(); // NEED TO BE SURE THIS IS ENOUGH. having problems with [] calls
            //return Source.ToString();
        }

        public string Process_VertexAndManyLines(IEdge _graphBaseEdge)
        {
            shouldUseCurrentPathForFirstVertexAppend = true;

            prepareBaseEdge(_graphBaseEdge);

            BeenList = new HashSet<IEdge>();
            BeenList_Keyword = new HashSet<IEdge>();
            newLinesBeenList = new HashSet<IEdge>();
            newLineDescentVisitedEdges = new HashSet<IEdge>();

            Source = new StringBuilder();
            Imports = new Dictionary<IVertex, IList<IVertex>>();
            VerticesDictionary = new Dictionary<IVertex, VertexData>();
            SubGraphVerticesDictionary = new Dictionary<IVertex, VertexData>();
            KeywordMatchedSubGraphEdges = new Dictionary<IEdge, KeywordMatch>();

            DoKeywordDefinitionContainLocalRoot_Dictionary = new Dictionary<IVertex, bool>();
            DoKeywordDefinitionContainStartInLocalRoot_Dictionary = new Dictionary<IVertex, bool>();
            keywordManyRootDictionary = new Dictionary<IVertex, KeywordManyRootData>();

            //

            GetLinksForSubGraphVertices_BaseEdge();
            GetLinksForSubGraphVertices_subVertexes(BaseEdge, null, 0);

            BeenList.Clear();

            MatchKeywords(BaseEdge, null, false);

            BeenList.Clear();

            //

            BeenList.Add(BaseEdge);

            //

            ImportImports(GraphUtil.GetQueryOutFirst(FormalTextLanguage, "DefaultImports", null));
            ImportImports(BaseEdge.To);

            AppendAsNew(BaseEdge.To);

            foreach (IEdge e in BaseEdge.To.OutEdgesRaw)
                ZeroCodeGraph2String_Reccurent(e, 1, BaseEdge, null);

            return Source.ToString();
        }

        public string Process_ManyLinesExcludingParent(IEdge _graphBaseEdge)
        {
            shouldUseCurrentPathForFirstVertexAppend = false;
            string txt = Process_EdgeAndManyLines_Inner(_graphBaseEdge);

            MultiLineString multiLineString = new MultiLineString(txt);

            if (multiLineString.NumberOfLines < 2)
                return "";

            multiLineString.RemoveLeftTab_ThreeTimes();

            return multiLineString.ToString(4, multiLineString.NumberOfLines);
        }

        public string Process(IEdge _graphBaseEdge, CodeRepresentationEnum codeRepresentation)
        {
            try
            {
                switch (codeRepresentation)
                {
                    case CodeRepresentationEnum.EdgeOneLine: return Process_EdgeOneLine(_graphBaseEdge);

                    case CodeRepresentationEnum.EdgeAndManyLines: return Process_EdgeAndManyLines(_graphBaseEdge);

                    case CodeRepresentationEnum.VertexAndManyLines: return Process_VertexAndManyLines(_graphBaseEdge);

                    case CodeRepresentationEnum.LinearizedManyLines: return Process_LinearizedManyLines(_graphBaseEdge);

                    case CodeRepresentationEnum.ManyLinesExcludingParent: return Process_ManyLinesExcludingParent(_graphBaseEdge);
                }

                return null;
            }
            catch (Exception ex)
            {
                UserInteractionUtil.ShowException(
                    "Graph2TextProcessing.Process",
                    ex.GetType().ToString() + " : " + ex.Message + "\n" + ex.StackTrace,
                    ExceptionLevelEnum.Error);

                return null;
            }
        }
    }
}
