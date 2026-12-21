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
        static readonly Regex KeywordSentencePlaceholderRegex =
            new Regex(@"\(\?(A)?(V)?<[a-zA-Z0-9_]+>\)");

        public IEdge BaseEdge;
        public HashSet<IEdge> BeenList;
        public HashSet<IEdge> BeenList_Keyword;

        HashSet<IEdge> newLineDescentVisitedEdges;
        public StringBuilder Source;

        private ImportScope importScope;

        public IDictionary<IVertex, VertexDataFast> VerticesDictionary;
        public IDictionary<IVertex, VertexDataFast> SubGraphVerticesDictionary;
        public IDictionary<IEdge, KeywordMatchFast> KeywordMatchedSubGraphEdges;

        public IDictionary<IVertex, bool> DoKeywordDefinitionContainLocalRoot_Dictionary;
        public IDictionary<IVertex, bool> DoKeywordDefinitionContainStartInLocalRoot_Dictionary;
        IDictionary<IVertex, KeywordManyRootFast> keywordManyRootDictionary;

        bool shouldUseCurrentPathForFirstVertexAppend;
        private readonly LinkWriterFast
            linkStringProcessor =
                new LinkWriterFast();
        private readonly Dictionary<IVertex,
            Dictionary<string, KeywordPlaceholderFast>>
                keywordPlaceholderCache =
                    new Dictionary<IVertex,
                        Dictionary<string, KeywordPlaceholderFast>>(
                            ReferenceEqualityComparer.Instance);

        internal bool TryGetImports(IVertex vertex, out List<ImportScope.Binding> imports)
        {
            return importsByTarget.TryGetValue(vertex, out imports);
        }

        internal bool ImportLinkResolvesToTarget(string candidate, IVertex target)
        {
            return candidate.Length != 0 &&
                importScope.Resolve(candidate, out IVertex resolved) == ImportScope.Resolution.Found &&
                ReferenceEquals(resolved, target);
        }

        internal string KeepRootLinkUnambiguous(string query, IVertex target, IVertex localParent = null)
        {
            if (!importScope.HasScopedImports || query.Length == 0)
                return query;

            ImportScope.Resolution resolution = importScope.Resolve(query, out IVertex resolved);
            bool importShadowsRoot = resolution == ImportScope.Resolution.Ambiguous ||
                (resolution == ImportScope.Resolution.Found && !ReferenceEquals(resolved, target));
            if (!importShadowsRoot && !IsShadowedByLocalName(query, target, localParent))
                return query;

            if (ReferenceEquals(MinusZero.Instance.Root.Get(false, query), target))
                return importScope.MakeRootLink(query);

            return query;
        }

        private static bool IsShadowedByLocalName(string query, IVertex target, IVertex localParent)
        {
            IVertex local = Text2GraphProcessing.ResolveLinkInParent(localParent, query, generating: true);
            return local != null && !ReferenceEquals(local, target);
        }

        private void IndexImports()
        {
            // Local declarations shadow inherited aliases even when nested below the fragment root.
            foreach (KeywordMatchFast match in KeywordMatchedSubGraphEdges.Values.Distinct())
                if (TryGetKeywordImport(match, out ImportScope.Kind kind, out string alias, out IVertex target))
                    importScope.AddLocal(kind, alias, target);

            importsByTarget = new Dictionary<IVertex, List<ImportScope.Binding>>(ReferenceEqualityComparer.Instance);
            foreach (ImportScope.Binding import in importScope.GetCandidates())
            {
                if (!importsByTarget.TryGetValue(import.Target, out List<ImportScope.Binding> bindings))
                {
                    bindings = new List<ImportScope.Binding>();
                    importsByTarget.Add(import.Target, bindings);
                }

                if (!bindings.Any(existing => existing.ImportKind == import.ImportKind && existing.Alias == import.Alias))
                    bindings.Add(import);
            }
        }

        const string NewLine = "\r\n";

        void SourceAppend(string s)
        {
            AppendLiteral(s);
        }

        int tabTimes;

        private void AppendLiteral(ReadOnlySpan<char> text)
        {
            int lineEnd;
            int extra = pendingLines;
            while ((lineEnd = text.IndexOf(NewLine.AsSpan())) >= 0)
            {
                Source.Append(text[..lineEnd]);
                for (int line = 0; line <= extra; line++)
                    Source.Append(NewLine);
                pendingLines = 0;
                Source.Append('\t', Math.Max(0, tabTimes));
                text = text[(lineEnd + NewLine.Length)..];
            }
            Source.Append(text);
        }

        bool omitFirstLineBreak = false;

        void AppendNewLineAndTabs()
        {

            if (!omitFirstLineBreak)
            {
                while (pendingLines > 0)
                {
                    Source.Append(NewLine);
                    pendingLines--;
                }
                Source.Append(NewLine).Append('\t', Math.Max(0, tabTimes));
            }

            omitFirstLineBreak = false;
        }

        int pendingLines = 0;

        bool IsNewLineEdge(IEdge e)
        {
            return e != null && e.Meta != null && GeneralUtil.CompareStrings(e.Meta.Value, "$NewLine");
        }

        bool AppendNewLines(IEdge e)
        {
            if (!IsNewLineEdge(e) || !newLinesBeenList.Add(e))
                return false;
            pendingLines++;
            return true;
        }

        void AppendAsLink(IVertex v, IEdge parent, bool hideLinkPrefix, IVertex localParent)
        {
            string toAppend;

            if (shouldUseCurrentPathForFirstVertexAppend && v == BaseEdge.To)
                toAppend = "$CodeRoot";
            else if (ReferenceEquals(v, MinusZero.Instance.Empty))
                toAppend = "$Empty";
            else
            {
                toAppend = linkStringProcessor.Process(
                    dict,
                    this,
                    v,
                    parent);
            }

            toAppend = TryConvertToCurrentBaseRelativeLink(toAppend, v);

            if (importScope.HasScopedImports && toAppend.Length > 0 && toAppend != "$CodeRoot" &&
                IsShadowedByLocalName(toAppend, v, localParent) && ImportLinkResolvesToTarget(toAppend, v))
            {
                toAppend = KeepRootLinkUnambiguous(
                    new RootLinkWriterFast().Process(dict, this, v), v, localParent);
            }

            SourceAppend(ZeroCodeCommon.stringToLinkString(dict, toAppend, hideLinkPrefix));
        }

        void AppendAsNew(IVertex v)
        {
            if (!IsNull(v))
                SourceAppend(ZeroCodeCommon.stringToNewVertexString(dict, v.Value.ToString()));
        }

        void AppendIs(IEdge e, IEdge parent)
        {
            SourceAppend("@$Is");
            AppendDoubleColon();

            if (!PreserveFullIsLink)
            {
                AppendAsLink(e.To, null, false, Owner(e));
                return;
            }

            string fullLink = new RootLinkWriterFast().Process(dict, this, e.To);
            SourceAppend(ZeroCodeCommon.stringToLinkString(dict, fullLink, false));
        }

        void AppendDoubleColon()
        {
            SourceAppend(" :: ");
        }

        private KeywordPlaceholderFast GetKeywordPlaceholderData(
            IVertex baseVertex,
            string placeholder)
        {
            if (!keywordPlaceholderCache.TryGetValue(
                baseVertex,
                out Dictionary<string,
                    KeywordPlaceholderFast> placeholders))
            {
                placeholders =
                    new Dictionary<string,
                        KeywordPlaceholderFast>(
                            StringComparer.Ordinal);
                keywordPlaceholderCache.Add(
                    baseVertex,
                    placeholders);
            }

            if (placeholders.TryGetValue(
                placeholder,
                out KeywordPlaceholderFast cached))
                return cached;

            KeywordPlaceholderFast found =
                FindKeywordPlaceholderData(
                    baseVertex,
                    placeholder);
            placeholders.Add(placeholder, found);
            return found;
        }

        private KeywordPlaceholderFast
            FindKeywordPlaceholderData(
                IVertex baseVertex,
                string placeholder)
        {
            if (GraphUtil.GetValueAndCompareStrings(
                baseVertex,
                placeholder))
                return new KeywordPlaceholderFast
                {
                    PatternVertex = baseVertex
                };

            foreach (IEdge edge in baseVertex.OutEdgesRaw)
            {
                if (GraphUtil.GetValueAndCompareStrings(
                    edge.To,
                    placeholder))
                    return new KeywordPlaceholderFast
                    {
                        PatternEdge = edge,
                        PatternVertex = edge.To
                    };

                if (!IsLink(edge))
                {
                    KeywordPlaceholderFast nested =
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
            KeywordMatchFast match,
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
                out KeywordManyRootFast cached))
                return cached.RootEdge;

            IEdge rootEdge =
                GetKeywordManyRootRecurrent(
                    new EdgeBase(
                        null,
                        null,
                        definition));
            keywordManyRootDictionary.Add(
                definition,
                new KeywordManyRootFast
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
                if (!IsLink(e))
                {
                    IEdge found =
                        GetKeywordManyRootRecurrent(e);

                    if (found != null)
                        return found;
                }
            }

            return null;
        }

        private bool TryGetKeywordImport(
            KeywordMatchFast match,
            out ImportScope.Kind kind,
            out string name,
            out IVertex target)
        {
            name = null;
            target = null;
            kind = ImportScope.Kind.Named;

            string meta;
            if (match.KeywordDefinition == dict.Import?.keywordVertex)
                meta = "$Import";
            else if (match.KeywordDefinition == dict.ImportMeta?.keywordVertex)
            {
                kind = ImportScope.Kind.NamedMeta;
                meta = "$ImportMeta";
            }
            else if (match.KeywordDefinition == dict.ImportDirect?.keywordVertex)
            {
                kind = ImportScope.Kind.Direct;
                meta = "$ImportDirect";
            }
            else if (match.KeywordDefinition == dict.ImportDirectMeta?.keywordVertex)
            {
                kind = ImportScope.Kind.DirectMeta;
                meta = "$ImportDirectMeta";
            }
            else
                return false;

            IEdge importEdge = match.MatchedEdges.FirstOrDefault(e => GraphUtil.GetValueAndCompareStrings(e.Meta, meta));
            if (importEdge?.To == null)
                return false;

            if (ImportScope.IsDirect(kind))
                target = importEdge.To;
            else
            {
                name = importEdge.To.Value?.ToString();
                target = match.MatchedEdges.FirstOrDefault(e => ReferenceEquals(e.Meta, importEdge.To))?.To;
            }

            return target != null;
        }

        bool AppendImportKeyword(IEdge keywordEdge)
        {
            KeywordMatchFast match = KeywordMatchedSubGraphEdges[keywordEdge];
            if (!TryGetKeywordImport(match, out ImportScope.Kind kind, out string name, out IVertex target))
                return false;

            string link = dict.CodeGraphLinkPrefix + KeepRootLinkUnambiguous(
                new RootLinkWriterFast().Process(dict, this, target), target, Owner(keywordEdge));
            string keyword = match.KeywordDefinition.Value.ToString();

            if (!ImportScope.IsDirect(kind))
                keyword = keyword.Replace("(?<name>)", ZeroCodeCommon.stringToNewVertexString(dict, name));

            keyword = keyword.Replace("(?<link>)", link);

            SourceAppend(keyword);

            return false;
        }

        bool AppendKeyword(IEdge keywordEdge, bool isNested, bool parentOmitsIndent)
        {
            KeywordMatchFast km = KeywordMatchedSubGraphEdges[keywordEdge];

            if (parentOmitsIndent)
                km.OmitIndent = true;

            if (!BeenList_Keyword.Add(keywordEdge))
                return false;

            foreach (IEdge matchedEdge in km.MatchedEdges)
                BeenList.Add(matchedEdge);

            bool whatToReturn = true;

            bool shouldDecreaseTabTimes = false;

            if (km.BaseEdge == keywordEdge)
            {
                bool shouldOmmit = false;
                if (!parentOmitsIndent &&
                    !km.DoKeywordDefinitionContainCRLF
                    && km.DoKeywordDefinitionContainLocalRoot
                    && !km.DoKeywordDefinitionContainStartInLocalRoot
                    && !km.IsStartInLocalRoot)
                {
                    shouldOmmit = true;
                    km.OmitIndent = true;
                }

                if (!isNested && !km.IsStartInLocalRoot)
                    AppendNewLineAndTabs();
                else if (km.RootIndent == 0)
                    if (!km.IsStartInLocalRoot && !shouldOmmit)
                    {
                        tabTimes++;
                        shouldDecreaseTabTimes = true;
                    }

                if (km.KeywordDefinition == dict.Import?.keywordVertex ||
                    km.KeywordDefinition == dict.ImportMeta?.keywordVertex ||
                    km.KeywordDefinition == dict.ImportDirect?.keywordVertex ||
                    km.KeywordDefinition == dict.ImportDirectMeta?.keywordVertex)
                    return AppendImportKeyword(keywordEdge);

                IEdge keywordManyRoot =
                    GetKeywordManyRoot(
                        km.KeywordDefinition);

                string sentence = (String)km.KeywordDefinition.Value;

                if (km.NewValue != null && km.NewValue != "")
                    SourceAppend("\"" + km.NewValue + "\" ");

                if (keywordManyRoot == null)
                {
                    ProcessSingleKeywordSentencePart(km, sentence, false, parentOmitsIndent);

                    IEdge be = km.BaseEdge;

                    string path = km.BaseEdgePath;

                    if (!IsLink(be))
                    {
                        if (km.DoKeywordDefinitionContainLocalRoot)
                            AppendSubVertices(km, be, path);
                        foreach (IEdge e in Children(be.To))
                        {
                            if (km.MatchedEdges.Contains(e) || ShouldSkipOutboundUnderLinearizedUxBaseEdge(be, e))
                                continue;

                            int savedIndent = tabTimes;
                            WriteEdge(e, tabTimes + 1, be, path);
                            tabTimes = savedIndent;
                        }
                    }

                    if (sentence.Contains("(?<SUB>)"))
                        whatToReturn = false;

                    if (shouldDecreaseTabTimes)
                        tabTimes--;

                }
                else
                {
                    int manyGroupEnd = sentence.IndexOf("*)");

                    int manyGroupStart = sentence.IndexOf("(*");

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

                    bool wasThereNewLine = ProcessSingleKeywordSentencePart(km, preManySentence, false, parentOmitsIndent);

                    wasThereNewLine =
                        ProcessManyKeywordSentencePart(
                            km,
                            manySentenceFirst,
                            manySentenceSecond,
                            keywordManyRoot,
                            wasThereNewLine,
                            parentOmitsIndent);

                    ProcessSingleKeywordSentencePart(km, postManySentence, wasThereNewLine, parentOmitsIndent);

                    if (shouldDecreaseTabTimes)
                        tabTimes--;

                }

                if (!IsLink(keywordEdge))
                    AppendSubVertices(km, keywordEdge, km.BaseEdgePath);

                return whatToReturn;
            }

            return false;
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

        private bool ProcessSingleKeywordSentencePart(KeywordMatchFast km, string sentence, bool wasThereNewLine, bool parentOmitsIndent)
        {
            int prevPos = 0;
            foreach (Match match in Placeholders(sentence))
                if (match.Value == "(?<SUB>)")
                {
                    if (wasThereNewLine)
                        Source.Append(dict.LineContinuationPrefix);
                    AppendLiteral(sentence.AsSpan(prevPos, match.Index - prevPos));
                    prevPos = match.Index + match.Length;

                    wasThereNewLine = AppendSubVertices(km, km.BaseEdge, km.BaseEdgePath);
                }
                else
                {
                    KeywordPlaceholderFast placeholder =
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
                        IsLink(e))
                        BeenList.Add(e);

                    ProcessSentencePart(km, sentence, ref prevPos, ref wasThereNewLine, match, e, parentOmitsIndent, keywordSubVertex);
                }

            if (wasThereNewLine)
                Source.Append(dict.LineContinuationPrefix);
            AppendLiteral(sentence.AsSpan(prevPos));

            return wasThereNewLine;
        }

        private bool ProcessManyKeywordSentencePart(
            KeywordMatchFast km,
            string sentenceFirst,
            string sentenceSecond,
            IEdge keywordManyRoot,
            bool wasThereNewLine,
            bool parentOmitsIndent)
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
                    Placeholders(sentence))
                {
                    KeywordPlaceholderFast placeholder =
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

                    if (IsLink(
                        graphManyRoot))
                        BeenList.Add(graphManyRoot);

                    ProcessSentencePart(
                        km,
                        sentence,
                        ref prevPos,
                        ref wasThereNewLine,
                        match,
                        edge,
                        parentOmitsIndent,
                        keywordSubVertex);
                }

                AppendLiteral(sentence.AsSpan(prevPos));
                rootMatchIndex = nextRootMatchIndex - 1;
            }

            return wasThereNewLine;
        }

        private void ProcessSentencePart(KeywordMatchFast km, string sentence, ref int prevPos, ref bool wasThereNewLine, Match match, IEdge e, bool parentOmitsIndent, IVertex keywordSubVertex)
        {

            if (wasThereNewLine)
                Source.Append(dict.LineContinuationPrefix);
            AppendLiteral(sentence.AsSpan(prevPos, match.Index - prevPos));
            prevPos = match.Index + match.Length;
            wasThereNewLine = false;

            if (e == null)
                return;
            if (e != km.BaseEdge && KeywordMatchedSubGraphEdges.TryGetValue(e, out var child) && child.BaseEdge == e)
                AppendKeyword(e, true, parentOmitsIndent);
            else if (!dict.EmptyKeywords.Contains(km.KeywordDefinition))
                AppendVertex(e, PathInMatch(km, e), false, false, false, keywordSubVertex);
            else
            {
                string rawValue = e.To.Value.ToString();
                string emitted = ZeroCodeCommon.stringToPossiblyEscapedString(dict, rawValue);
                if (rawValue.Length > 0 && !emitted.StartsWith(dict.EscapedSequencePrefix) &&
                    ZeroCodeCommon.testIfIsKeywordSubstring(0, rawValue, dict.allKeywordsSubstringsDictionary, null))
                    emitted = ZeroCodeCommon.surroundWithEscape(dict, emitted);
                SourceAppend(emitted);

            }
        }

        private bool AppendSubVertices(KeywordMatchFast km, IEdge baseEdge, string basePath)
        {
            bool wasThereNewLine = false;

            bool wasFirstNewLine = false;

            foreach (IEdge e in Children(baseEdge.To))
            {
                if (km.BaseEdge != baseEdge && !km.MatchedEdges.Contains(e))
                {
                    bool shouldSkip = ShouldSkipOutboundUnderLinearizedUxBaseEdge(baseEdge, e);

                    if (shouldSkip)
                    {
                        continue;
                    }

                    if (KeywordMatchedSubGraphEdges.ContainsKey(e))
                    {

                        KeywordMatchFast km_for_e = KeywordMatchedSubGraphEdges[e];

                        if (wasFirstNewLine == false && km_for_e.IsStartInLocalRoot == false)
                        {
                            tabTimes++;
                            wasFirstNewLine = true;
                            wasThereNewLine = true;
                        }
                    }
                    AppendEdge(e, null, basePath + "\\" + Segment(e), km.OmitIndent);
                }
                if (km.DoKeywordDefinitionContainLocalRoot && km.MatchedEdges.Contains(e) && KeywordMatchedSubGraphEdges[e] != km)
                {
                    bool shouldSkip = ShouldSkipOutboundUnderLinearizedUxBaseEdge(baseEdge, e);

                    if (shouldSkip)
                    {
                        continue;
                    }

                    AppendEdge(e, null, basePath + "\\" + Segment(e), km.OmitIndent);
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

            if (IsLink(e))
                return false;

            if (SubGraphVerticesDictionary.ContainsKey(e.To) && SubGraphVerticesDictionary[e.To].LinkString == path)
                return true;
            else
                return false;
        }

        bool AppendEdge(IEdge e, IEdge parent, string path, bool parentOmitsIndent)
        {
            if (!ZeroCodeUtil.FilterEdgeForGraph2TextProcessing(e))
                return false;

            if (KeywordMatchedSubGraphEdges.ContainsKey(e))
            {
                if (ShouldAppendKeywordHere(e, path) || EffectiveMeta(e)?.Value?.ToString() == "NextExpression")
                    return AppendKeyword(e, false, parentOmitsIndent);
                else
                    if (KeywordMatchedSubGraphEdges[e].BaseEdge.To != e.To)
                    {
                        return true;
                    }
            }

            if (AppendNewLines(e))
                return false;

            AppendNewLineAndTabs();

            bool prefixAppended = false;

            if (!IsNullOrEmpty(EffectiveMeta(e)))
            {
                AppendPrefix();
                prefixAppended = true;
                AppendAsLink(EffectiveMeta(e), parent, false, Owner(e));
                AppendDoubleColon();
            }
            return AppendVertex(e, path, prefixAppended, true, false, null);
        }

        private bool AppendVertex(IEdge e, string path, bool prefixAppended, bool appendSuffix, bool hideLinkPrefix, IVertex keywordSubVertex)
        {
            bool forceNewVertex = false;

            if (keywordSubVertex != null && GraphUtil.ExistQueryOut(keywordSubVertex, "$$ForceNewVertex", null))
                forceNewVertex = true;

            // The shared sentinel is a reference. A distinct vertex whose value is
            // the string "$Empty" is still a literal and must keep its quotes.
            if ((IsLink(e) || ReferenceEquals(e.To, MinusZero.Instance.Empty)) && !forceNewVertex)
            {
                if (appendSuffix && !prefixAppended)
                    AppendPrefix();
                AppendAsLink(e.To, null, hideLinkPrefix, Owner(e));

                if (appendSuffix)
                    AppendSuffix();

                return false;
            }
            else
            {
                bool vertexIsNew = IsVertexNew(e, path);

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

                    AppendAsLink(e.To, null, hideLinkPrefix, Owner(e));

                    if (appendSuffix)
                        AppendSuffix();

                    return false;
                }
            }
        }

        private bool IsVertexNew(IEdge e, string path)
        {
            if (!SubGraphVerticesDictionary.TryGetValue(e.To, out var eVertexData))
                return false;

            if (eVertexData.LinkString == "" && shouldUseCurrentPathForFirstVertexAppend && e.To == BaseEdge.To)
                return false;

            if (!eVertexData.VertexHasBeenAppendedAsNew && shouldUseCurrentPathForFirstVertexAppend)
            {
                if (path != null)
                {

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

        void AppendPrefix()
        {
            SourceAppend(dict.CodeGraphVertexPrefix);
        }

        void AppendSuffix()
        {
            SourceAppend(dict.CodeGraphVertexSuffix);
        }

        void WriteEdge(IEdge baseEdge, int level, IEdge parent, string path)
        {

            if (BeenList.Contains(baseEdge))
            {
                // A matched edge may still own a trailing blank line below its last argument.
                if (!newLineDescentVisitedEdges.Add(baseEdge))
                    return;

                if (baseEdge.To != null && !IsLink(baseEdge))
                {
                    foreach (IEdge childEdge in Children(baseEdge.To))
                    {
                        if (IsNewLineEdge(childEdge))
                        {
                            WriteEdge(childEdge, level, baseEdge, path);
                            continue;
                        }

                        if (!BeenList.Contains(childEdge))
                            continue;

                        if (IsLink(childEdge))
                            continue;

                        WriteEdge(childEdge, level, baseEdge, path);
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

            if (IsNewLineEdge(baseEdge))
            {
                return;
            }

            path = ChildPath(path, baseEdge);

            if (GeneralUtil.CompareStrings(baseEdge.Meta, "$Is") && baseEdge.To == EffectiveMeta(parent) && !KeywordMatchedSubGraphEdges.ContainsKey(baseEdge))
            {
                AppendNewLineAndTabs();

                AppendPrefix();
                    AppendIs(baseEdge, parent);
                AppendSuffix();

                BeenList.Add(baseEdge);
                return;
            }

            bool isLink = IsLink(baseEdge);

            KeywordMatchFast thisKm = null;

            if (KeywordMatchedSubGraphEdges.ContainsKey(baseEdge))
                if (ShouldAppendKeywordHere(baseEdge, path))
                {
                    thisKm = KeywordMatchedSubGraphEdges[baseEdge];
                    thisKm.RootIndent = level;
                }

            bool appendAsNew = AppendEdge(baseEdge, parent, path, false);

            if (!appendAsNew)
                isLink = true;

            BeenList.Add(baseEdge);

            if (!isLink)
                foreach (IEdge e in Children(baseEdge.To))
                {
                    bool shouldSkip = ShouldSkipOutboundUnderLinearizedUxBaseEdge(baseEdge, e);

                    if (shouldSkip)
                        continue;

                    int newLevel = level + 1;

                    if (KeywordMatchedSubGraphEdges.ContainsKey(e))
                    {
                        KeywordMatchFast localKm = KeywordMatchedSubGraphEdges[e];

                        if (localKm.IsStartInLocalRoot)
                        {
                            if (thisKm != null)
                                newLevel = thisKm.RootIndent;
                            else
                                newLevel = level;
                        }
                    }

                    WriteEdge(e, newLevel, baseEdge, path);
                }
        }
    }

}
