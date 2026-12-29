using m0.Foundation;
using m0.Graph;
using m0.Store.FileSystem;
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
    public class Text2GraphProcessing 
    {
        public class TextRange
        {
            public int begLine;
            public int endLine;
            public bool isNonParameterRange;
        }

        public class KeywordInfo
        {
            public bool HasLocalRoot;
            public string LocalRootKeywordsGroup;
            public bool NonSelfRecursiveParameters;
            public bool hasCRLF;
        }

        public class ParsingStack
        {
            public Dictionary<IVertex, int> sameStartPosKewords = new Dictionary<IVertex, int>();

            //

            Text2GraphProcessing processing;

            public ParsingStack parentStack;

            public int begLine;
            public int endLine;

            public int lineNo;
            public LineInfo currentLineInfo;

            public string currentLineNoTabs;
            public zstring zcurrentLineNoTabs;

            public IVertex LocalRoot;

            public IVertex lastAddedVertex;
            public IVertex lastAddedVertexParent;

            // First vertex added directly under the line parent. $NewLine hangs here,
            // not on the innermost atom (lastAddedVertex), so Graph2Text sees it
            // on the keyword base edge before the next statement.
            public IVertex lineParent;
            public IVertex lineRootVertex;

            public int newLineCount;

            public bool skipParse = false;
            public int parseRecurrentReturnNo = -1;

            public int memory_tabCount = -1;
            public bool can_initialize_memory_tabCount = true;

            public Dictionary<object, TextRange> subTextRanges;            

            public ParsingStack(Text2GraphProcessing _parent, ParsingStack _parentStack, int _begLine, int _endLine)
            {
                processing = _parent;
                parentStack = _parentStack;
                begLine = _begLine;
                endLine = _endLine;
               
                lineNo = begLine - 1;

                subTextRanges = new Dictionary<object, TextRange>();
            }

            public ParsingStack(ParsingStack _parentStack)
            {
                sameStartPosKewords = _parentStack.sameStartPosKewords;

                ///

                processing = _parentStack.processing;

                parentStack = _parentStack;

                begLine = _parentStack.begLine;
                endLine = _parentStack.endLine;

                lineNo = _parentStack.lineNo;
                currentLineInfo = _parentStack.currentLineInfo;

                currentLineNoTabs = _parentStack.currentLineNoTabs;
                zcurrentLineNoTabs = new zstring(currentLineNoTabs);

                LocalRoot = _parentStack.LocalRoot;

                lastAddedVertex = _parentStack.lastAddedVertex;
                lastAddedVertexParent = _parentStack.lastAddedVertexParent;
                lineParent = _parentStack.lineParent;
                lineRootVertex = _parentStack.lineRootVertex;
                newLineCount = _parentStack.newLineCount;

                skipParse = _parentStack.skipParse;
                parseRecurrentReturnNo = _parentStack.parseRecurrentReturnNo;

                memory_tabCount = _parentStack.memory_tabCount;

                can_initialize_memory_tabCount = _parentStack.can_initialize_memory_tabCount;

                subTextRanges = _parentStack.subTextRanges;
            }

            public override int GetHashCode()
            {
                return sameStartPosKewords.GetHashCode()
                + processing.GetHashCode()
                + parentStack.GetHashCode()
                + begLine.GetHashCode()
                + endLine.GetHashCode()
                + lineNo.GetHashCode()
                + currentLineInfo.GetHashCode()
                + currentLineNoTabs.GetHashCode()
                + LocalRoot.GetHashCode()
                + lastAddedVertex.GetHashCode()
                + lastAddedVertexParent.GetHashCode()
                + newLineCount.GetHashCode()
                + skipParse.GetHashCode()
                + parseRecurrentReturnNo.GetHashCode()
                + memory_tabCount.GetHashCode()
                + can_initialize_memory_tabCount.GetHashCode()
                + subTextRanges.GetHashCode();
            }

            public void copyFrom(ParsingStack copyFrom)
            {
                sameStartPosKewords = copyFrom.sameStartPosKewords;

                ///

                processing = copyFrom.processing;

                parentStack = copyFrom;

                begLine = copyFrom.begLine;
                endLine = copyFrom.endLine;

                lineNo = copyFrom.lineNo;
                currentLineInfo = copyFrom.currentLineInfo;

                currentLineNoTabs = copyFrom.currentLineNoTabs;
                zcurrentLineNoTabs = copyFrom.zcurrentLineNoTabs;

                LocalRoot = copyFrom.LocalRoot;

                lastAddedVertex = copyFrom.lastAddedVertex;
                lastAddedVertexParent = copyFrom.lastAddedVertexParent;
                lineParent = copyFrom.lineParent;
                lineRootVertex = copyFrom.lineRootVertex;
                newLineCount = copyFrom.newLineCount;

                skipParse = copyFrom.skipParse;
                parseRecurrentReturnNo = copyFrom.parseRecurrentReturnNo;

                memory_tabCount = copyFrom.memory_tabCount;
                can_initialize_memory_tabCount = copyFrom.can_initialize_memory_tabCount;
            }

            public int getThisTabCount()
            {
                return currentLineInfo.tabCount;
            }

            public int getPrevTabCount()
            {
                int currentLine = lineNo - 1;

                while (true)
                {
                    if (currentLine == -1)
                        return 0;

                    if (!processing.lineInfoList[currentLine].isEmpty)
                        return processing.lineInfoList[currentLine].tabCount; // to be corrected // why?

                    currentLine--;
                }
            }

            public int getNextLineWithSameTabCount()
            {
                List<LineInfo> li = processing.lineInfoList;
                int iterationLineNo = lineNo + 1;

                while (iterationLineNo < li.Count 
                    && li[iterationLineNo].tabCount != li[lineNo].tabCount)
                    iterationLineNo++;

                if (iterationLineNo == li.Count) 
                    return -1;

                if (li[iterationLineNo].tabCount != li[lineNo].tabCount)
                    return -1;

                return iterationLineNo;
            }

            public int getNextLineWithLessTabCountIfNextLineHasMoreTabCount()
            {
                List<LineInfo> li = processing.lineInfoList;

                if (lineNo >= li.Count - 1)
                    return -1;

                if (li[lineNo + 1].tabCount <= currentLineInfo.tabCount)
                    return -1;

                int iterationLineNo = lineNo + 1;

                while (iterationLineNo < li.Count
                    && li[iterationLineNo].tabCount > li[lineNo].tabCount)
                    iterationLineNo++;

                if (iterationLineNo == li.Count)
                    return -1;

                return iterationLineNo;
            }

            HashSet<LineInfo> lineInfosThatResultedNewLine = new HashSet<LineInfo>();

            public bool parseNextLine()
            {
                if (skipParse)
                {
                    skipParse = false;

                    return true;
                }

                if (lineNo >= endLine)
                    return false;

                lineNo++;

                currentLineInfo = processing.lineInfoList[lineNo];

                if (currentLineInfo.isEmpty)
                {
                    currentLineNoTabs = "";
                    zcurrentLineNoTabs = new zstring("");
                }
                else
                {
                    currentLineNoTabs = processing.text.Substring(currentLineInfo.lineBeg, currentLineInfo.lineEnd - currentLineInfo.lineBeg + 1);
                    zcurrentLineNoTabs = new zstring(currentLineNoTabs);
                }

                // and now check if there are only whitespaces

                //if (ZeroCodeUtil.IsStringOnlyWhiteSpaces(currentLineNoTabs))
                if (currentLineInfo.isEmpty)
                {
                    if (!lineInfosThatResultedNewLine.Contains(currentLineInfo))
                    {
                        newLineCount++;
                        lineInfosThatResultedNewLine.Add(currentLineInfo);
                    }

                    return parseNextLine();
                }

                return true;
            }

            public bool goToLine(int newLineNo)
            {
                if (newLineNo > endLine)
                    return false;
                
                currentLineInfo = processing.lineInfoList[newLineNo];
                zcurrentLineNoTabs = new zstring(currentLineNoTabs);

                lineNo = newLineNo;

                if (currentLineInfo.isEmpty)
                {
                    currentLineNoTabs = "";
                    zcurrentLineNoTabs = new zstring("");
                }
                else
                {
                    currentLineNoTabs = processing.text.Substring(currentLineInfo.lineBeg, currentLineInfo.lineEnd - currentLineInfo.lineBeg + 1);
                    zcurrentLineNoTabs = new zstring(currentLineNoTabs);
                }

                // we will do not do this now BUT might think about it in future

                // and now check if there are only whitespaces

                /*if (ZeroCodeUtil.isStringOnlyWhiteSpaces(currentLineNoTabs))
                {
                    newLineCount++;
                    return parseNextLine();
                }*/

                return true;
            }

        }

        FormalTextLanguageDictinaries dict;        

        // PARSER AUTO TEST SECTION

        /*int l1089 = 10;
        int l1149_dict = 0;
        int l1149_parent = 1;

        int L1009_left = 0;
        int L1009_right = 3;*/

        int l1089 = -1;
        int l1149_dict = -1;
        int l1149_parent = 1;

        int L1009_left = 0;
        int L1009_right = 1;

        //

        IVertex FormalTextLanguage;

        IVertex lastAddedVertex;

        //

        IVertex errorList;

        // PROCESS dependent

        public IVertex baseVertex;
        IVertex processBaseEdgeTo;
        Dictionary<IVertex, List<IEdge>> textualChildrenOrderByParent;

        string text;
        zstring ztext;

        public List<LineInfo> lineInfoList;

        //

        IVertex r = m0.MinusZero.Instance.Root;    
        
        ImportScope importScope;

        class PendingImportResolution
        {
            public string Link;
            public ImportScope.Binding Binding;
        }

        class DeferredVertexLinkResolution
        {
            public Text2GraphProcessing Owner;
            public IVertex From;
            public IVertex Meta;
            public IVertex OtherEndpoint;
            public string Link;
            public IEdge PlaceholderEdge;
            public int PlaceholderOccurrence;
            public bool IsMeta;
        }

        static readonly List<DeferredVertexLinkResolution>
            deferredVertexLinkResolutions =
                new List<DeferredVertexLinkResolution>();

        List<PendingImportResolution> pendingImportResolutions;
        Dictionary<string, IVertex> resolvedPendingImports;

        void PrepareImportList(ImportScope scope, int importIndent)
        {
            importScope = scope;
            pendingImportResolutions =
                new List<PendingImportResolution>();
            resolvedPendingImports =
                new Dictionary<string, IVertex>(
                    StringComparer.OrdinalIgnoreCase);

            PrepareTextImports(dict.Import, ImportScope.Kind.Named, importIndent);
            PrepareTextImports(dict.ImportMeta, ImportScope.Kind.NamedMeta, importIndent);
            PrepareTextImports(dict.ImportDirect, ImportScope.Kind.Direct, importIndent);
            PrepareTextImports(dict.ImportDirectMeta, ImportScope.Kind.DirectMeta, importIndent);
        }

        void AddPreparedImport(
            ImportScope.Kind kind,
            string alias,
            string link)
        {
            if (importScope.TryGetRootQuery(link, out string rootQuery))
                link = rootQuery;

            IVertex target = r.Get(false, link);
            ImportScope.Binding binding = importScope.AddLocal(kind, alias, target);
            if (target != null && target != MinusZero.Instance.Empty)
                return;

            pendingImportResolutions.Add(
                new PendingImportResolution
                {
                    Link = link,
                    Binding = binding
                });
        }

        bool TryGetCurrentStoreRelativeImportLink(
            string link,
            out string relativeLink)
        {
            relativeLink = null;

            const string storeSegment = "$Store:";
            int storeSegmentPosition = link.IndexOf(
                storeSegment,
                StringComparison.Ordinal);

            if (storeSegmentPosition < 0)
                return false;

            string fileLink = link
                .Substring(0, storeSegmentPosition)
                .TrimEnd('\\')
                .Replace("'", "");

            if (!StoreFileIdentifiersMatch(fileLink))
                return false;

            relativeLink = link.Substring(
                storeSegmentPosition +
                storeSegment.Length);
            return true;
        }

        bool StoreFileIdentifiersMatch(string fileLink)
        {
            if (baseVertex?.Store == null ||
                string.IsNullOrEmpty(fileLink))
                return false;

            string normalizedImportedFileIdentifier =
                fileLink.Replace('/', '\\');
            string normalizedCurrentStoreIdentifier =
                baseVertex.Store.Identifier.Replace(
                    '/',
                    '\\');
            StringComparison fileIdentifierComparison =
                OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;

            if (string.Equals(
                normalizedImportedFileIdentifier,
                normalizedCurrentStoreIdentifier,
                fileIdentifierComparison))
                return true;

            try
            {
                string importedFileIdentifier =
                    FileSystemUtil.GetCanonicalFileIdentifier(
                        fileLink);

                return GeneralUtil.CompareStrings(
                    importedFileIdentifier,
                    baseVertex.Store.Identifier);
            }
            catch
            {
                return false;
            }
        }

        bool TryGetCurrentStoreStartQuery(
            string link,
            out string inStoreQuery)
        {
            inStoreQuery = null;

            if (string.IsNullOrEmpty(link) ||
                !link.StartsWith(
                    "Start:",
                    StringComparison.OrdinalIgnoreCase))
                return false;

            int storeBoundary = link.IndexOf(
                @"\\",
                StringComparison.Ordinal);

            if (storeBoundary < 0)
                return false;

            string fileLink = link
                .Substring(0, storeBoundary)
                .TrimEnd('\\')
                .Replace("'", "");
            string query = link.Substring(storeBoundary + 2);

            if (string.IsNullOrEmpty(query))
                return false;

            if (!StoreFileIdentifiersMatch(fileLink))
                return false;

            inStoreQuery = query;
            return true;
        }

        bool IsCurrentStoreStartLink(string link)
        {
            string inStoreQuery;

            return TryGetCurrentStoreStartQuery(
                link,
                out inStoreQuery);
        }

        bool IsRetryableStoreLink(string link)
        {
            if (!string.IsNullOrEmpty(link) && importScope.TryGetRootQuery(link, out string rootQuery))
                link = rootQuery;

            return IsStoreQualifiedLink(link) ||
                IsCurrentStoreStartLink(link);
        }

        void ResolvePendingImportsAfterParse()
        {
            foreach (PendingImportResolution pendingImport
                in pendingImportResolutions)
            {
                IVertex target = ResolveImportDeclarationTarget(pendingImport.Link);
                if (IsUnresolvedImportTarget(target))
                    continue;

                pendingImport.Binding.Target = target;

                resolvedPendingImports[
                    NormalizeImportLink(pendingImport.Link)] =
                    target;

                if (TryGetCurrentStoreRelativeImportLink(
                    pendingImport.Link,
                    out string resolvedRelativeLink))
                {
                    resolvedPendingImports[
                        NormalizeImportLink(resolvedRelativeLink)] =
                        target;
                }
            }
        }

        private IVertex ResolveImportDeclarationTarget(string link)
        {
            if (string.IsNullOrEmpty(link))
                return null;
            if (importScope.TryGetRootQuery(link, out string rootQuery))
                link = rootQuery;
            if (!TryGetCurrentStoreRelativeImportLink(link, out string relativeLink))
                return r.Get(false, link);

            IVertex target = ToVertexMock2VertexByLinkString(new ToVertexMock(link, parseRoot));
            if (!IsUnresolvedImportTarget(target))
                return target;

            string localQuery = relativeLink.TrimStart('\\');
            foreach (IVertex localVertex in new[] { parseRoot }
                .Concat(GraphUtil.GetSubGraphWithoutLinksAsList(parseRoot)).Distinct())
            {
                target = localVertex.Get(false, localQuery);
                if (!IsUnresolvedImportTarget(target))
                    return target;
            }

            return ResolveNestedLocalImportUsingGraphQueries(localQuery);
        }

        private static bool IsImportTargetEdge(IVertex owner, IVertex meta)
        {
            if (meta?.Value == null || ReferenceEquals(meta, MinusZero.Instance.Empty))
                return false;
            if (meta.Value.ToString() is "$ImportDirect" or "$ImportDirectMeta")
                return true;

            // Named imports have a companion edge whose meta is the exact alias vertex.
            return GraphUtil.GetQueryOut(owner, "$Import", meta.Value).Any(e => ReferenceEquals(e.To, meta)) ||
                GraphUtil.GetQueryOut(owner, "$ImportMeta", meta.Value).Any(e => ReferenceEquals(e.To, meta));
        }

        static string NormalizeImportLink(string link)
        {
            return (link ?? "")
                .Replace('/', '\\')
                .Replace("'", "")
                .Trim();
        }

        bool TryGetResolvedPendingImport(
            string link,
            out IVertex target)
        {
            target = null;

            if (resolvedPendingImports == null)
                return false;

            string normalizedLink = NormalizeImportLink(link);

            if (resolvedPendingImports.TryGetValue(
                normalizedLink,
                out target))
            {
                return !IsUnresolvedImportTarget(target);
            }

            if (TryGetCurrentStoreRelativeImportLink(
                link,
                out string relativeLink) &&
                resolvedPendingImports.TryGetValue(
                    NormalizeImportLink(relativeLink),
                    out target))
            {
                return !IsUnresolvedImportTarget(target);
            }

            target = null;
            return false;
        }

        static bool IsUnresolvedImportTarget(IVertex target)
        {
            return target == null ||
                target == MinusZero.Instance.Empty ||
                GeneralUtil.CompareStrings(target.Value, "") ||
                GeneralUtil.CompareStrings(target.Value, "$Empty");
        }

        // A deferred instance may have an empty value. That is a real vertex.
        // Import lookup still uses IsUnresolvedImportTarget, which treats "" as a miss.
        static bool IsUnresolvedDeferredVertex(IVertex target)
        {
            return target == null ||
                target == MinusZero.Instance.Empty ||
                target is ToVertexMock ||
                GeneralUtil.CompareStrings(target.Value, "$Empty");
        }

        static bool IsLiveLocalPathTarget(IVertex target)
        {
            return target != null &&
                target != MinusZero.Instance.Empty &&
                !(target is ToVertexMock) &&
                target.DisposedState == DisposeStateEnum.Live;
        }

        static bool IsStoreQualifiedLink(string link)
        {
            return !string.IsNullOrEmpty(link) &&
                link.IndexOf(
                    "$Store:",
                    StringComparison.Ordinal) >= 0;
        }

        static bool HasUnresolvedParentType(IVertex parent)
        {
            if (parent == null)
                return false;

            foreach (IEdge isEdge in GraphUtil.GetQueryOut(parent, "$Is", null))
            {
                if (isEdge.To is ToVertexMock ||
                    IsUnresolvedImportTarget(isEdge.To))
                    return true;
            }

            return false;
        }

        bool AddDeferredVertexLinkResolution(
            IEdge placeholderEdge,
            string link,
            bool isMeta)
        {
            if (placeholderEdge == null)
                return false;

            if (string.IsNullOrEmpty(link))
                return false;

            bool isStoreQualifiedLink = IsRetryableStoreLink(link);
            bool parentHasUnresolvedType =
                HasUnresolvedParentType(placeholderEdge.From);

            if (!isStoreQualifiedLink && !parentHasUnresolvedType)
                return false;

            int occurrence = GetMatchingEdgeOccurrence(
                placeholderEdge.From,
                placeholderEdge);

            if (occurrence < 0)
                return false;

            lock (deferredVertexLinkResolutions)
            {
                foreach (DeferredVertexLinkResolution pending
                    in deferredVertexLinkResolutions)
                {
                    if (object.ReferenceEquals(
                            pending.PlaceholderEdge,
                            placeholderEdge) &&
                        pending.IsMeta == isMeta)
                        return true;
                }

                deferredVertexLinkResolutions.Add(
                    new DeferredVertexLinkResolution
                    {
                        Owner = this,
                        From = placeholderEdge.From,
                        Meta = placeholderEdge.Meta,
                        OtherEndpoint = isMeta
                            ? placeholderEdge.To
                            : placeholderEdge.Meta,
                        Link = link,
                        PlaceholderEdge = placeholderEdge,
                        PlaceholderOccurrence = occurrence,
                        IsMeta = isMeta
                    });
            }

            return true;
        }

        IEdge FindDeferredVertexLinkEdge(
            DeferredVertexLinkResolution pending)
        {
            if (pending == null || pending.From == null)
                return null;

            if (pending.PlaceholderEdge != null &&
                pending.From.OutEdgesRaw.Contains(
                    pending.PlaceholderEdge))
                return pending.PlaceholderEdge;

            int occurrence = 0;

            foreach (IEdge edge in pending.From.OutEdgesRaw)
            {
                if (pending.IsMeta)
                {
                    if (edge.Meta != MinusZero.Instance.Empty ||
                        !object.ReferenceEquals(
                            edge.To,
                            pending.OtherEndpoint))
                        continue;
                }
                else if (!object.ReferenceEquals(edge.Meta, pending.Meta) ||
                    edge.To != MinusZero.Instance.Empty)
                    continue;

                occurrence++;

                if (occurrence == pending.PlaceholderOccurrence)
                    return edge;
            }

            return null;
        }

        int ResolveDeferredVertexLinks()
        {
            List<DeferredVertexLinkResolution> pendingResolutions;
            int resolvedCount = 0;

            lock (deferredVertexLinkResolutions)
            {
                pendingResolutions =
                    deferredVertexLinkResolutions
                        .Where(
                            pending =>
                                object.ReferenceEquals(
                                    pending.Owner,
                                    this))
                        .ToList();
            }

            foreach (DeferredVertexLinkResolution pending
                in pendingResolutions)
            {
                IEdge placeholderEdge =
                    FindDeferredVertexLinkEdge(pending);

                if (placeholderEdge == null)
                {
                    lock (deferredVertexLinkResolutions)
                        deferredVertexLinkResolutions.Remove(pending);

                    resolvedCount++;
                    continue;
                }

                ResolvePendingImportsAfterParse();

                if (!IsRetryableStoreLink(pending.Link) &&
                    HasUnresolvedParentType(pending.From))
                    continue;

                IVertex target = !pending.IsMeta && IsImportTargetEdge(placeholderEdge.From, placeholderEdge.Meta)
                    ? ResolveImportDeclarationTarget(pending.Link)
                    : null;
                if (IsUnresolvedDeferredVertex(target))
                    target = ToVertexMock2VertexByLinkString(new ToVertexMock(pending.Link, pending.From));

                if (IsUnresolvedDeferredVertex(target))
                    continue;

                IEdge resolvedEdge;

                if (pending.IsMeta)
                {
                    resolvedEdge =
                        placeholderEdge.From.AddEdge(
                            target,
                            placeholderEdge.To);
                }
                else
                {
                    resolvedEdge =
                        GraphUtil.ReplaceEdge(
                            placeholderEdge.From,
                            placeholderEdge,
                            target);
                }

                ReplaceRememberedTextualChildEdge(
                    placeholderEdge.From,
                    placeholderEdge,
                    resolvedEdge);

                if (pending.IsMeta)
                    placeholderEdge.From.DeleteEdge(
                        placeholderEdge);

                lock (deferredVertexLinkResolutions)
                {
                    foreach (DeferredVertexLinkResolution relatedPending
                        in deferredVertexLinkResolutions)
                    {
                        if (!object.ReferenceEquals(
                                relatedPending.From,
                                placeholderEdge.From))
                            continue;

                        bool refersToReplacedEdge =
                            object.ReferenceEquals(
                                relatedPending.PlaceholderEdge,
                                placeholderEdge);

                        if (!refersToReplacedEdge)
                            continue;

                        relatedPending.PlaceholderEdge =
                            resolvedEdge;
                        relatedPending.Meta =
                            resolvedEdge.Meta;
                        relatedPending.OtherEndpoint =
                            relatedPending.IsMeta
                                ? resolvedEdge.To
                                : resolvedEdge.Meta;
                        relatedPending.PlaceholderOccurrence =
                            GetMatchingEdgeOccurrence(
                                resolvedEdge.From,
                                resolvedEdge);
                    }
                }

                lock (deferredVertexLinkResolutions)
                    deferredVertexLinkResolutions.Remove(pending);

                resolvedCount++;
            }

            return resolvedCount;
        }

        void UpdateDeferredVertexLinkEdges(
            IVertex parent,
            IDictionary<IEdge, IEdge> recreatedEdgeByOriginal)
        {
            if (parent == null ||
                recreatedEdgeByOriginal == null ||
                recreatedEdgeByOriginal.Count == 0)
                return;

            lock (deferredVertexLinkResolutions)
            {
                foreach (DeferredVertexLinkResolution pending
                    in deferredVertexLinkResolutions)
                {
                    if (!object.ReferenceEquals(pending.Owner, this) ||
                        !object.ReferenceEquals(pending.From, parent) ||
                        pending.PlaceholderEdge == null)
                        continue;

                    IEdge recreatedEdge;
                    if (!recreatedEdgeByOriginal.TryGetValue(
                            pending.PlaceholderEdge,
                            out recreatedEdge))
                        continue;

                    pending.PlaceholderEdge = recreatedEdge;
                    pending.Meta = recreatedEdge.Meta;
                    pending.OtherEndpoint = pending.IsMeta
                        ? recreatedEdge.To
                        : recreatedEdge.Meta;
                    pending.PlaceholderOccurrence =
                        GetMatchingEdgeOccurrence(
                            parent,
                            recreatedEdge);
                }
            }
        }

        static bool deferredVertexLinkRetryInProgress;

        internal static void RetryAllDeferredVertexLinks()
        {
            List<Text2GraphProcessing> owners;

            lock (deferredVertexLinkResolutions)
            {
                if (deferredVertexLinkRetryInProgress)
                    return;

                deferredVertexLinkRetryInProgress = true;

                owners =
                    deferredVertexLinkResolutions
                        .Select(
                            pending => pending.Owner)
                        .Where(
                            owner => owner != null)
                        .Distinct()
                        .ToList();
            }

            try
            {
                bool madeProgress;
                int retryCount = 0;

                do
                {
                    madeProgress = false;

                    foreach (Text2GraphProcessing owner in owners)
                        if (owner.ResolveDeferredVertexLinks() > 0)
                            madeProgress = true;

                    retryCount++;
                }
                while (madeProgress && retryCount < 100);
            }
            finally
            {
                try
                {
                    foreach (Text2GraphProcessing owner in owners)
                        owner.RestoreOutgoingEdgesToTextualOrder();
                }
                finally
                {
                    lock (deferredVertexLinkResolutions)
                        deferredVertexLinkRetryInProgress = false;
                }
            }
        }

        IVertex ResolveNestedLocalImportUsingGraphQueries(
            string localQuery)
        {
            int pathSeparatorPosition = localQuery.IndexOf(
                '\\',
                StringComparison.Ordinal);
            if (pathSeparatorPosition <= 0 ||
                pathSeparatorPosition >= localQuery.Length - 1)
                return null;

            string nestedQuery =
                localQuery.Substring(
                    pathSeparatorPosition + 1);
            IEnumerable<IVertex> localVertices =
                new[] { parseRoot }.Concat(
                    GraphUtil.GetSubGraphWithoutLinksAsList(
                        parseRoot));
            string nestedMeta;
            string nestedValue;
            ZeroCodeUtil.GetQueryFirstAndSecondPart(
                dict,
                nestedQuery,
                out nestedMeta,
                out nestedValue);

            foreach (IVertex localVertex
                in localVertices.Distinct())
            {
                IVertex target = localVertex.Get(
                    false,
                    localQuery);

                if (IsUnresolvedImportTarget(target))
                {
                    target = localVertex.Get(
                        false,
                        nestedQuery);
                }

                if (!IsUnresolvedImportTarget(target) &&
                    GeneralUtil.CompareStrings(
                        target.Value,
                        nestedValue))
                    return target;

                target = GraphUtil.GetQueryOutFirst(
                    localVertex,
                    null,
                    nestedValue);

                if (!IsUnresolvedImportTarget(target) &&
                    GeneralUtil.CompareStrings(
                        target.Value,
                        nestedValue))
                    return target;
            }

            if (string.IsNullOrWhiteSpace(nestedValue))
            {
                int valueSeparatorPosition =
                    nestedQuery.LastIndexOf(
                        ':');
                if (valueSeparatorPosition >= 0)
                    nestedValue =
                        nestedQuery.Substring(
                            valueSeparatorPosition + 1).Trim();
            }

            return GraphUtil.DeepFindOneByValue(
                parseRoot,
                nestedValue,
                false);
        }

        void PrepareTextImports(ImportInformation definition, ImportScope.Kind kind, int importIndent)
        {
            if (definition == null)
                return;

            int lineIndex = 0;
            foreach (Match match in Regex.Matches(text, definition.regexpString))
            {
                while (lineIndex + 1 < lineInfoList.Count &&
                    lineInfoList[lineIndex + 1].lineBeg_NoTrim <= match.Index)
                    lineIndex++;

                if (lineIndex >= lineInfoList.Count)
                    break;

                LineInfo line = lineInfoList[lineIndex];
                if (line.isEmpty || line.startsWithLineContinuation || line.tabCount != importIndent ||
                    match.Index > line.lineBeg)
                    continue;

                string alias = ImportScope.IsDirect(kind) ? null :
                    ZeroCodeCommon.stringFromNewVertexString(
                        dict, dict.NewVertexPrefix + match.Groups["name"].Value + dict.NewVertexSuffix);
                AddPreparedImport(
                    kind,
                    alias,
                    match.Groups["link"].Value);
            }
        }

        static IVertex smb;

        static IVertex NewLine_meta;

        void setupHelpVariables_onlyOnce()
        {
            if (smb == null)
            {
                IVertex System = GraphUtil.GetQueryOutFirst(MinusZero.Instance.Root, null, "System");

                IVertex Meta = GraphUtil.GetQueryOutFirst(System, null, "Meta");

                smb = GraphUtil.GetQueryOutFirst(Meta, null, "Base");                

                NewLine_meta = GraphUtil.GetQueryOutFirst(smb, null, "$NewLine");
            }
        }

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

            List<KeyValuePair<IVertex, List<IEdge>>> parentsInTextualOrder =
                textualChildrenOrderByParent.ToList();

            foreach (KeyValuePair<IVertex, List<IEdge>> pair in parentsInTextualOrder)
            {
                IVertex parent = pair.Key;

                if (onlyParent != null && !object.ReferenceEquals(parent, onlyParent))
                    continue;

                if (pair.Value == null)
                    continue;

                List<IEdge> currentEdges = parent.OutEdgesRaw.ToList();

                if (currentEdges.Count < 2)
                    continue;

                List<IEdge> remainingEdges = currentEdges.ToList();
                List<IEdge> reorderedEdges = new List<IEdge>();

                foreach (IEdge edge in pair.Value)
                {
                    IEdge matchedEdge;

                    if (TryTakeEdgeByReference(remainingEdges, edge, out matchedEdge))
                        reorderedEdges.Add(matchedEdge);
                }

                reorderedEdges.AddRange(remainingEdges);

                if (HasSameEdgeReferencesInTheSameOrder(currentEdges, reorderedEdges))
                    continue;

                if (reorderedEdges.Count != currentEdges.Count)
                    continue;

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
                List<IEdge> recreatedSuffix = new List<IEdge>();
                Dictionary<IEdge, IEdge> recreatedEdgeByOriginal =
                    new Dictionary<IEdge, IEdge>();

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
        }

        private static int GetMatchingEdgeOccurrence(IVertex parent, IEdge referenceEdge)
        {
            if (parent == null || referenceEdge == null)
                return -1;

            int occurrence = 0;

            foreach (IEdge edge in parent.OutEdgesRaw)
                if (edge != null
                    && GeneralUtil.CompareStrings(edge.Meta, referenceEdge.Meta)
                    && GeneralUtil.CompareStrings(edge.To, referenceEdge.To))
                {
                    occurrence++;

                    if (object.ReferenceEquals(edge, referenceEdge))
                        return occurrence;
                }

            return -1;
        }

        static bool CrlfOperatorIsEscapedAt(string lineText, int at)
        {
            return at > 0 && lineText[at - 1] == '\\';
        }

        static bool LineContainsUnescapedCrlfOperator(string lineText, string crlfOperator)
        {
            if (string.IsNullOrEmpty(lineText) || string.IsNullOrEmpty(crlfOperator))
                return false;

            int from = 0;

            while (from <= lineText.Length - crlfOperator.Length)
            {
                int at = lineText.IndexOf(crlfOperator, from, StringComparison.Ordinal);

                if (at < 0)
                    return false;

                if (!CrlfOperatorIsEscapedAt(lineText, at))
                    return true;

                from = at + crlfOperator.Length;
            }

            return false;
        }

        int LineIndexAtOrBefore(int textPos)
        {
            if (lineInfoList == null || lineInfoList.Count == 0)
                return -1;

            int found = -1;

            for (int i = 0; i < lineInfoList.Count; i++)
            {
                LineInfo info = lineInfoList[i];

                if (info.lineBeg_NoTrim > textPos)
                    break;

                found = i;

                if (textPos <= info.lineEnd_NoTrim)
                    break;
            }

            return found;
        }

        void MoveParsingStackForwardToConsumedPosition(ParsingStack s, int consumedEndPos)
        {
            if (s == null || consumedEndPos <= 0)
                return;

            int target = consumedEndPos - 1;

            if (text != null && target >= text.Length)
                target = text.Length - 1;

            if (target < 0)
                return;

            int lineIndex = LineIndexAtOrBefore(target);

            if (lineIndex <= s.lineNo)
                return;

            s.goToLine(lineIndex);
        }

        struct LocalPathSegment
        {
            public string Meta;
            public string To;
            public int Index;
        }

        bool LinkHasLocalPathSyntax(string link)
        {
            if (string.IsNullOrEmpty(link))
                return false;

            if (!string.IsNullOrEmpty(dict.SetIndexPrefix) &&
                link.IndexOf(dict.SetIndexPrefix, StringComparison.Ordinal) >= 0)
                return true;

            return !string.IsNullOrEmpty(dict.MetaSeparator) &&
                link.IndexOf(dict.MetaSeparator, StringComparison.Ordinal) >= 0;
        }

        int FindUnescapedToken(string text, string token, int start)
        {
            bool inEscape = false;

            for (int i = start; i < text.Length; i++)
            {
                char c = text[i];

                if (!inEscape && c == dict.EscapedSequencePrefix)
                {
                    inEscape = true;
                    continue;
                }

                if (inEscape &&
                    c == dict.EscapedSequenceSuffix &&
                    (i == 0 || text[i - 1] != dict.EscapeCharacter))
                {
                    inEscape = false;
                    continue;
                }

                if (!inEscape && ZeroCodeUtil.TryStringMatch(text, i, token))
                    return i;
            }

            return -1;
        }

        string UnescapeLocalPathAtom(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return raw;

            if (raw.Length < 2 ||
                raw[0] != dict.EscapedSequencePrefix ||
                raw[raw.Length - 1] != dict.EscapedSequenceSuffix)
                return raw;

            string inner = raw.Substring(1, raw.Length - 2);
            char escapeCharacter = dict.EscapeCharacter;
            string forbidden = ZeroCodeCommon.forbidden.ToString();

            inner = inner.Replace(
                string.Concat(escapeCharacter, escapeCharacter),
                forbidden);
            inner = inner.Replace(
                string.Concat(escapeCharacter, dict.EscapedSequencePrefix),
                dict.EscapedSequencePrefix.ToString());

            if (dict.EscapedSequencePrefix != dict.EscapedSequenceSuffix)
                inner = inner.Replace(
                    string.Concat(escapeCharacter, dict.EscapedSequenceSuffix),
                    dict.EscapedSequenceSuffix.ToString());

            inner = inner.Replace(escapeCharacter.ToString() + "r", "\r");
            inner = inner.Replace(escapeCharacter.ToString() + "n", "\n");
            inner = inner.Replace(escapeCharacter.ToString() + "t", "\t");
            inner = inner.Replace(forbidden, escapeCharacter.ToString());

            return inner;
        }

        bool TryParseLocalPathSegment(string segment, out LocalPathSegment parsed)
        {
            parsed = new LocalPathSegment();

            if (string.IsNullOrEmpty(segment))
                return false;

            string body = segment;

            if (!string.IsNullOrEmpty(dict.SetIndexPrefix))
            {
                int indexAt = -1;
                int from = 0;

                while (from < segment.Length)
                {
                    int at = FindUnescapedToken(segment, dict.SetIndexPrefix, from);

                    if (at < 0)
                        break;

                    indexAt = at;
                    from = at + dict.SetIndexPrefix.Length;
                }

                if (indexAt >= 0)
                {
                    if (string.IsNullOrEmpty(dict.SetIndexPostfix) ||
                        !segment.EndsWith(dict.SetIndexPostfix))
                        return false;

                    int innerBeg = indexAt + dict.SetIndexPrefix.Length;
                    int innerEnd = segment.Length - dict.SetIndexPostfix.Length;

                    if (innerEnd < innerBeg)
                        return false;

                    string inner = segment.Substring(innerBeg, innerEnd - innerBeg).Trim();

                    if (inner.Length >= 2 &&
                        inner[0] == dict.NewVertexPrefix &&
                        inner[inner.Length - 1] == dict.NewVertexSuffix)
                        inner = inner.Substring(1, inner.Length - 2).Trim();

                    int index;

                    if (!int.TryParse(inner, out index) || index < 1)
                        return false;

                    parsed.Index = index;
                    body = segment.Substring(0, indexAt);
                }
            }

            int colonAt = string.IsNullOrEmpty(dict.MetaSeparator)
                ? -1
                : FindUnescapedToken(body, dict.MetaSeparator, 0);

            if (colonAt >= 0)
            {
                string metaRaw = body.Substring(0, colonAt);
                string toRaw = body.Substring(colonAt + dict.MetaSeparator.Length);
                string meta = UnescapeLocalPathAtom(metaRaw);

                parsed.Meta = string.IsNullOrEmpty(meta) ? null : meta;

                // An empty to is the writer's empty instance value.
                // With no index the walk prefers that unique edge, then a unique meta-only edge.
                parsed.To = toRaw.Length == 0 ? "" : UnescapeLocalPathAtom(toRaw);
            }
            else
            {
                parsed.Meta = null;
                parsed.To = UnescapeLocalPathAtom(body);
            }

            return true;
        }

        List<string> SplitLocalPath(string link)
        {
            List<string> parts = new List<string>();
            StringBuilder current = new StringBuilder();
            bool inEscape = false;

            for (int i = 0; i < link.Length; i++)
            {
                char c = link[i];

                if (!inEscape && c == dict.EscapedSequencePrefix)
                {
                    inEscape = true;
                    current.Append(c);
                    continue;
                }

                if (inEscape &&
                    c == dict.EscapedSequenceSuffix &&
                    (i == 0 || link[i - 1] != dict.EscapeCharacter))
                {
                    inEscape = false;
                    current.Append(c);
                    continue;
                }

                if (!inEscape && c == dict.QuerySlash)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                    continue;
                }

                current.Append(c);
            }

            parts.Add(current.ToString());
            return parts;
        }

        IVertex WalkLocalPath(
            IVertex start,
            List<LocalPathSegment> segments,
            int fromSegment)
        {
            if (start == null || start.DisposedState != DisposeStateEnum.Live)
                return null;

            if (fromSegment >= segments.Count)
                return start;

            IVertex current = start;

            for (int i = fromSegment; i < segments.Count; i++)
            {
                LocalPathSegment segment = segments[i];
                bool emptyInstanceTo = segment.Index == 0 &&
                    segment.Meta != null &&
                    segment.To != null &&
                    segment.To.Length == 0;

                IList<IEdge> matches;

                if (emptyInstanceTo)
                {
                    matches = GraphUtil.GetQueryOut(current, segment.Meta, "");

                    if (matches.Count != 1)
                    {
                        IList<IEdge> anyMatches = GraphUtil.GetQueryOut(current, segment.Meta, null);

                        if (anyMatches.Count == 1)
                            matches = anyMatches;
                    }
                }
                else
                    matches = GraphUtil.GetQueryOut(current, segment.Meta, segment.To);

                IEdge chosen = null;

                if (segment.Index > 0)
                {
                    if (segment.Index > matches.Count)
                        return null;

                    chosen = matches[segment.Index - 1];
                }
                else if (matches.Count != 1)
                    return null;
                else
                    chosen = matches[0];

                if (chosen == null ||
                    chosen.To == null ||
                    chosen.To is ToVertexMock ||
                    chosen.To == MinusZero.Instance.Empty ||
                    chosen.To.DisposedState != DisposeStateEnum.Live)
                    return null;

                current = chosen.To;
            }

            return current;
        }

        IVertex TryResolveLocalPath(string link)
        {
            List<string> rawSegments = SplitLocalPath(link);

            if (rawSegments.Count == 0)
                return null;

            List<LocalPathSegment> segments = new List<LocalPathSegment>();

            foreach (string raw in rawSegments)
            {
                LocalPathSegment parsed;

                if (!TryParseLocalPathSegment(raw, out parsed))
                    return null;

                segments.Add(parsed);
            }

            IVertex found = WalkLocalPath(parseRoot, segments, 0);

            if (IsLiveLocalPathTarget(found))
                return found;

            // $ParseRoot's child is the file content root. Its value is often
            // empty, and the first path segment is that root's child.
            IVertex fileRoot = null;

            if (parseRoot != null && parseRoot.DisposedState == DisposeStateEnum.Live)
            {
                IEdge fileRootEdge = parseRoot.FirstOrDefault();

                if (fileRootEdge != null)
                    fileRoot = fileRootEdge.To;
            }

            if (fileRoot != null &&
                fileRoot != parseRoot &&
                fileRoot.DisposedState == DisposeStateEnum.Live)
            {
                found = WalkLocalPath(fileRoot, segments, 0);

                if (IsLiveLocalPathTarget(found))
                    return found;
            }

            // MoveAllParseRootEdgesToBaseVertex copies the file-root value onto
            // baseVertex and moves that root's edges with it. The full path
            // then starts at baseVertex, including the first segment.
            if (IsLiveLocalPathTarget(baseVertex))
            {
                found = WalkLocalPath(baseVertex, segments, 0);

                if (IsLiveLocalPathTarget(found))
                    return found;
            }

            // A file whose own value is the first to-segment keeps that vertex
            // and walks the remaining segments from there.
            if (baseVertex != null &&
                segments.Count > 0 &&
                segments[0].Meta == null &&
                segments[0].Index == 0 &&
                segments[0].To != null &&
                GeneralUtil.CompareStrings(baseVertex.Value, segments[0].To))
            {
                found = WalkLocalPath(baseVertex, segments, 1);

                if (IsLiveLocalPathTarget(found))
                    return found;
            }

            return null;
        }

        IVertex ToVertexMock2VertexByLinkString(ToVertexMock mock)
        {
            string link = "";
            if (mock.mockData != null)
                link = mock.mockData.ToString();

            if (importScope.TryGetRootQuery(link, out string rootQuery))
            {
                if (TryGetResolvedPendingImport(rootQuery, out IVertex rootTarget))
                    return rootTarget;

                return r.Get(false, rootQuery) ?? MinusZero.Instance.Empty;
            }

            if (TryGetCurrentStoreStartQuery(link, out string inStoreQuery))
            {
                IVertex inStoreTarget =
                    ToVertexMock2VertexByLinkString(
                        new ToVertexMock(
                            inStoreQuery,
                            mock.parentVertex));

                if (!IsUnresolvedImportTarget(inStoreTarget))
                    return inStoreTarget;

                return MinusZero.Instance.Empty;
            }

            if (link.Length == 0)
                return MinusZero.Instance.Root;

            if (GeneralUtil.CompareStrings(link, "$CodeRoot"))
                return processBaseEdgeTo;

            if (TryGetResolvedPendingImport(
                link,
                out IVertex resolvedImport))
                return resolvedImport;

            IVertex local = ResolveLinkInParent(mock.parentVertex, link);
            if (local != null)
                return local;

            ImportScope.Resolution resolution = importScope.Resolve(link, out IVertex importedVertex);
            if (resolution == ImportScope.Resolution.Found)
                return importedVertex;
            // Ambiguous default imports can appear after a meta reparse, when the
            // live package and a detached previous copy both answer the same name.
            // Keep looking in the graph currently being parsed before giving up.

            // Colon and <<"n">> links are walked edge by edge. One $ParseRoot
            // query string drops a second colon segment such as User:\Address:.
            if (LinkHasLocalPathSyntax(link))
            {
                IVertex localPathVertex = TryResolveLocalPath(link);

                if (localPathVertex != null &&
                    localPathVertex != MinusZero.Instance.Empty &&
                    !(localPathVertex is ToVertexMock))
                    return localPathVertex;
            }

            // try from local root

            string parseRootQuery = @"$ParseRoot" + dict.MetaSeparator + @"\\" + link;

            IVertex tryIf = baseVertex.Get(false, parseRootQuery);

            if (tryIf != null && !(tryIf is ToVertexMock))
                return tryIf;

            return MinusZero.Instance.Empty;
        }

        internal static IVertex ResolveLinkInParent(IVertex parent, string link, bool generating = false)
        {
            if (parent == null)
                return null;

            foreach (IEdge isEdge in GraphUtil.GetQueryOut(parent, "$Is", null))
            {
                IVertex value = SearchForParentLink_Is(link, isEdge);
                if (value != null)
                    return value;
            }

            foreach (IEdge inEdge in parent.InEdgesRaw)
            {
                IVertex value = SearchForParentLink(link, inEdge);
                if (value != null)
                    return value;
            }

            // Exclude outgoing link placeholders which have not been resolved yet.
            foreach (IEdge localEdge in GraphUtil.GetQueryOut(parent, null, link))
                if (!(localEdge.To is ToVertexMock) &&
                    !IsUnresolvedImportTarget(localEdge.To) &&
                    (!generating || !VertexOperations.IsLink(localEdge)))
                    return localEdge.To;

            return null;
        }

        private static IVertex SearchForParentLink(string link, IEdge inEdge)
        {
            if (GeneralUtil.CompareStrings(inEdge.Meta.Value, link)) // 2026.04.11 wtf ?
                return inEdge.Meta;

            //IVertex found = inEdge.Meta.Get(false, link); // ??? for sure XXX I do not know why it works, but it should be there. perhaps
                                                          // YYY huston fisttPart variable to be simple run time query                                                                     

            IVertex found = GraphUtil.GetQueryOutFirst(inEdge.Meta, null, link);

            if (found != null)
                return found;

            IVertex edgeTargetVertex = GraphUtil.GetQueryOutFirst(inEdge.Meta, "$EdgeTarget", null);
            if (edgeTargetVertex != null)
            {
                //found = edgeTargetVertex.Get(false, link);

                found = GraphUtil.GetQueryOutFirst(edgeTargetVertex, null, link);

                if (found != null)
                    return found;
            }

            return null;
        }

        private static IVertex SearchForParentLink_Is(string link, IEdge isEdge)
        {            
            return isEdge.To.Get(false, link);
        }

        IVertex processLink(string link, IVertex parent)
        {
            return new ToVertexMock(link, parent);            
        }

        public enum keywordTryingState { keywordCharacter, parameter, waiting, matched}

        public class keywordTryingData
        {
            public Text2GraphProcessing parent;
            public IVertex keywordVertex;
            public String keyword;
            public zstring zkeyword;

            public keywordTryingState state;
            public int currentPositionInKeyword;
            
            public int waitingUntilPositionInText;
            public int matchedOnPositionInText;

            public string currentlyProcessedParameterName;
            public string afterParameterString;
            public zstring zafterParameterString;

            public int multiParameterCount = 0;

            public Dictionary<string, List<object>> parameters = new Dictionary<string, List<object>>();

            public keywordTryingData LocalRootNext;

            public object lastAddedParameter;
            public bool isCurrentlyProcessedSubParameter;            

            //

            string multiParameterSeparator;
            zstring zmultiParameterSeparator;
            string multiParameterString;
            zstring zmultiParameterString;
            string multiParamPlusSeparatorString;
            string multiParameterAfterParamBeforeSeparator;
            string multiParameterAfterSeparatorString;
            zstring zmultiParameterAfterSeparatorString;

            int currentPositionInMultiParamPlusSeparatorString = -1;

            int multiParameterStringBegPosition = -1;
            int multiParameterStringEndPosition = -1;

            bool lastCharWasSkippedSpace; // space support            

            public keywordTryingData(keywordTryingData source, Text2GraphProcessing _parent)
            {                
                parent = _parent;
                keywordVertex = source.keywordVertex;
                keyword = source.keyword;
                zkeyword = source.zkeyword;
                currentPositionInKeyword = source.currentPositionInKeyword;
                state = source.state;
                currentlyProcessedParameterName = source.currentlyProcessedParameterName;
                afterParameterString = source.afterParameterString;
                zafterParameterString = new zstring(afterParameterString);
            }

            static Dictionary<string, string> keywordNoSpacesDict = new Dictionary<string, string>();

            public string removeSpaces(string s)
            {
                if (keywordNoSpacesDict.ContainsKey(s))
                    return keywordNoSpacesDict[s];
                else
                {
                    string noSpaces = "";

                    List<string> l = ZeroCodeUtil.TokenizeKeyword(s, true);

                    foreach (string t in l)
                    {
                       // MinusZero.Instance.Log(-1, "T", t);
                        if (!ZeroCodeUtil.IsStringOnlyWhiteSpaces(t))
                            noSpaces += t.Trim(new Char[]{' '});
                        else
                            noSpaces += t;
                    }

                    keywordNoSpacesDict.Add(s, noSpaces);

                    return noSpaces;
                }
            }

            public keywordTryingData(IVertex k, Text2GraphProcessing _processing)
            {
                parent = _processing;
                keywordVertex = k;
                
                //keyword = (String)keywordVertex.Value;

                keyword = removeSpaces((String)keywordVertex.Value);

                zkeyword = new zstring(keyword);

               // MinusZero.Instance.Log(-1, "KTD", keyword);

                currentPositionInKeyword = 0;
                state = keywordTryingState.keywordCharacter; // that and rest of the fields will be updated in the _tryKeyword
            }

            public int getMatchedOnPositionInText_Reccurent()
            {
                if (LocalRootNext == null)
                    return this.matchedOnPositionInText;

                return LocalRootNext.getMatchedOnPositionInText_Reccurent();
            }

            static zstring bracket_star = new zstring("(*");
            static zstring bracket_plus = new zstring("(+");
            static zstring plus_bracket = new zstring("+)");
            static zstring star_bracket = new zstring("*)");
            static zstring anglebracket_bracket = new zstring(">)");

            public bool currentPositionInKeyword_isParameterMatch(ParsingStack s, int curSpos)
            {
                 if(ZeroCodeUtil.TryStringMatch(zkeyword, currentPositionInKeyword, bracket_star) &&!isInMultiParameter())
                  {
                      if(ZeroCodeUtil.TryStringMatch(zkeyword, currentPositionInKeyword+2, bracket_plus))
                      {
                        int multiParameterSeparatorEndPos = ZeroCodeUtil.GetNextMatch(zkeyword, currentPositionInKeyword + 4, plus_bracket);

                        multiParameterSeparator = keyword.Substring(currentPositionInKeyword + 4, multiParameterSeparatorEndPos - currentPositionInKeyword - 4);
                        zmultiParameterSeparator = new zstring(multiParameterSeparator);

                        multiParameterStringBegPosition = multiParameterSeparatorEndPos + 2;

                        multiParameterStringEndPosition = ZeroCodeUtil.GetNextMatch(zkeyword, multiParameterSeparatorEndPos, star_bracket) + 1;

                        multiParameterString = keyword.Substring(multiParameterStringBegPosition, multiParameterStringEndPosition - multiParameterStringBegPosition - 1);
                        zmultiParameterString = new zstring(multiParameterString);

                        multiParamPlusSeparatorString = multiParameterString + multiParameterSeparator;
                    }
                    else
                    {
                        multiParameterSeparator = "";
                        zmultiParameterSeparator = new zstring(multiParameterSeparator);

                        multiParameterStringBegPosition = currentPositionInKeyword + 2;

                        multiParameterStringEndPosition = ZeroCodeUtil.GetNextMatch(zkeyword, multiParameterStringBegPosition, star_bracket) + 1;

                        multiParameterString = keyword.Substring(multiParameterStringBegPosition, multiParameterStringEndPosition - multiParameterStringBegPosition - 1);
                        zmultiParameterString = new zstring(multiParameterString);

                        multiParamPlusSeparatorString = multiParameterString;
                    }

                    int multiParameterAfterParamBeg = ZeroCodeUtil.GetNextMatch(zmultiParameterString, 4, anglebracket_bracket) + 2;

                    multiParameterAfterParamBeforeSeparator = multiParameterString.Substring(multiParameterAfterParamBeg);

                    multiParameterAfterSeparatorString = ZeroCodeUtil.GetNextCharacterPartFromKeyword_startingFromNonParameter(
                        zkeyword, multiParameterStringEndPosition + 1);
                    zmultiParameterAfterSeparatorString = new zstring(multiParameterAfterSeparatorString);

                    if (ZeroCodeUtil.TabRemove_tryStringMatch(parent.ztext, curSpos, zkeyword.Substring(multiParameterStringEndPosition + 1), s.currentLineInfo.tabCount))
                    {
                        currentPositionInKeyword = multiParameterStringEndPosition + 1;
                    }
                    else
                    {// if there ARE muli parameters at all!
                        currentPositionInMultiParamPlusSeparatorString = 0;
                        multiParameterCount ++;
                    }
                }

                if (isInMultiParameter())
                {
                    if (ZeroCodeUtil.TryStringMatch(multiParamPlusSeparatorString, currentPositionInMultiParamPlusSeparatorString, "(?<"))
                        return true;
                    else
                        return false;
                }
                
                if (isSubPlus1(curSpos))
                {
                    isCurrentlyProcessedSubParameter = true;
                    return false;
                }else
                    isCurrentlyProcessedSubParameter = false;

                if (ZeroCodeUtil.TryStringMatch(keyword, currentPositionInKeyword, "(?<"))
                    return true;
                else
                    return false;
            }

            public bool isCurrentlyProcessedParameterAtom()
            {
                if (currentlyProcessedParameterName.EndsWith("Atom"))
                    return true;

                return false;
            }

            bool isInMultiParameter() // do not need that now, but maybe in the future?
            {
                return currentPositionInMultiParamPlusSeparatorString != -1;
                //return currentPositionInKeyword >= multiParameterStringBegPosition && currentPositionInKeyword <= multiParameterStringEndPosition;
            }

            public bool currentPositionCharacter_isCharacterMatch(ParsingStack s, int curPos)
            {
                //MinusZero.Instance.Log(1, "isCharacterMatch", curPos + " ? "+ keyword[currentPositionInKeyword] + " | curPositionInKeyword:"+currentPositionInKeyword);

                lastCharWasSkippedSpace = false;

                if (isInMultiParameter())
                {
                    if ((currentPositionInMultiParamPlusSeparatorString == multiParameterString.Length // after multi param string
                       || (multiParameterCount > 1 && currentPositionInMultiParamPlusSeparatorString == 0)) // after multi param and no separator
                       // && keyword[multiParameterStringEndPosition + 1] == v) // we are going out of multi
                       && ZeroCodeUtil.TabRemove_tryStringMatch(parent.ztext,curPos,zkeyword.Substring(multiParameterStringEndPosition + 1), s.currentLineInfo.tabCount)) // this is the way
                    {
                        currentPositionInKeyword = multiParameterStringEndPosition + 1;
                        currentPositionInMultiParamPlusSeparatorString = -1; // out of multi
                        return true;
                    }

                    if (multiParamPlusSeparatorString[currentPositionInMultiParamPlusSeparatorString] == parent.text[curPos])
                        return true;
                    else
                    {
                        if (parent.text[curPos] == ' ')
                        {
                            lastCharWasSkippedSpace = true;
                            return true;
                        }

                        return false;
                    }
                }

                if (keyword[currentPositionInKeyword] == parent.text[curPos])                   
                    return true;
                else
                {
                    if (parent.text[curPos] == ' ')
                    {
                        lastCharWasSkippedSpace = true;
                        return true;
                    }

                    return false;
                }
            }

            public void PrepareParameterAndAfterParameterString(int curSpos)
            {
                int currentPosition;
                string str;
                zstring zstr;

                if (isInMultiParameter())
                {
                    //MinusZero.Instance.Log(1, "GetParameter", "MULTI: currentPositionInMultiParamPlusSeparatorString:"+ currentPositionInMultiParamPlusSeparatorString);
                    currentPosition = currentPositionInMultiParamPlusSeparatorString;
                    str = multiParamPlusSeparatorString;
                    zstr = new zstring(str);
                }
                else
                {
                    //MinusZero.Instance.Log(1, "GetParameter", "NORMAL");
                    currentPosition = currentPositionInKeyword;
                    str = keyword;
                    zstr = new zstring(str);
                }

                int begCurrentPosition = currentPosition;

                currentPosition = ZeroCodeUtil.GetNextMatch(zstr, currentPosition + 2, anglebracket_bracket) + 2;
                currentlyProcessedParameterName = str.Substring(begCurrentPosition + 3, currentPosition - begCurrentPosition - 5);

                if (isInMultiParameter())
                {
                    if (currentPosition == multiParameterString.Length)
                    {
                        multiParameterAfterSeparatorString = ZeroCodeUtil.GetNextCharacterPartFromKeyword_startingFromNonParameter(
                            zkeyword, multiParameterStringEndPosition + 1);
                        zmultiParameterAfterSeparatorString = new zstring(multiParameterAfterSeparatorString);

                        int whatMatch = ZeroCodeUtil.GetNextMatch_twoAtOnce(parent.ztext, curSpos,
                            zmultiParameterSeparator,
                            zmultiParameterAfterSeparatorString);

                        if (whatMatch == 0)
                        {
                            afterParameterString = "";
                            zafterParameterString = new zstring(afterParameterString);
                        }

                        if (whatMatch == 1)
                        {
                            afterParameterString = multiParameterSeparator;
                            zafterParameterString = new zstring(afterParameterString);
                        }

                        if (whatMatch == 2)
                        {
                            afterParameterString = multiParameterAfterSeparatorString;
                            zafterParameterString = new zstring(afterParameterString);
                        }
                    }
                    else
                    {
                        int whatMatch = ZeroCodeUtil.GetNextMatch_twoAtOnce(parent.ztext, curSpos,
                            new zstring(multiParameterAfterParamBeforeSeparator + multiParameterSeparator),
                            new zstring(multiParameterAfterParamBeforeSeparator + zmultiParameterAfterSeparatorString));

                        if (whatMatch == 0)
                            afterParameterString = "";

                        if (whatMatch == 1)
                            afterParameterString = multiParameterAfterParamBeforeSeparator + multiParameterSeparator;

                        if (whatMatch == 2)
                            afterParameterString = multiParameterAfterParamBeforeSeparator + multiParameterAfterSeparatorString;
                    }
                }
                else
                {
                    afterParameterString = ZeroCodeUtil.GetNextCharacterPartFromKeyword_startingFromNonParameter(zstr, currentPosition);
                    zafterParameterString = new zstring(afterParameterString);
                }

                //MinusZero.Instance.Log(1, "GetParameter", "currentlyProcessedParameterName:"+ currentlyProcessedParameterName+" curPosition:" + currentPosition+ " afterParameterString:"+ afterParameterString);

                state = keywordTryingState.parameter;

                if (isInMultiParameter())
                {
                    currentPositionInMultiParamPlusSeparatorString = currentPosition - 1;
                    currentPositionInKeyword_Increase(curSpos);
                }
                else
                    currentPositionInKeyword = currentPosition;

            }

            private bool isSubPlus1(int curSpos)
            {
                if (ZeroCodeUtil.TryStringMatch(keyword, currentPositionInKeyword + 1, "(?<SUB>)") && parent.text[curSpos] != ' ')
                    return true;

                return false;
            }

            public bool NextPatternCharacterIsNewline()
            {
                if (state != keywordTryingState.keywordCharacter)
                    return false;

                char next;

                if (isInMultiParameter())
                {
                    if (multiParamPlusSeparatorString == null
                        || currentPositionInMultiParamPlusSeparatorString < 0
                        || currentPositionInMultiParamPlusSeparatorString >= multiParamPlusSeparatorString.Length)
                        return false;

                    next = multiParamPlusSeparatorString[currentPositionInMultiParamPlusSeparatorString];
                }
                else
                {
                    if (keyword == null
                        || currentPositionInKeyword < 0
                        || currentPositionInKeyword >= keyword.Length)
                        return false;

                    next = keyword[currentPositionInKeyword];
                }

                return next == '\r' || next == '\n';
            }

            public void currentPositionInKeyword_Increase(int curSpos)
            {
                if (isSubPlus1(curSpos))
                {
                    currentPositionInKeyword += 9;
                    return;
                }
                
                if (isInMultiParameter())
                {
                    if (!lastCharWasSkippedSpace)
                    {
                        if (currentPositionInMultiParamPlusSeparatorString < multiParamPlusSeparatorString.Length - 1)
                        {
                            currentPositionInMultiParamPlusSeparatorString++;
                        }
                        else
                        {
                            currentPositionInMultiParamPlusSeparatorString = -1;
                            //  multiParameterCount++;
                        }
                    }

                        //MinusZero.Instance.Log(1, "currentPositionInKeyword_Increase", "MULTI:" + currentPositionInMultiParamPlusSeparatorString);
                    }
                else
                {
                    if (!lastCharWasSkippedSpace)
                        currentPositionInKeyword++;
                    //MinusZero.Instance.Log(1, "currentPositionInKeyword_Increase", "NORMAL:" + currentPositionInKeyword);
                }
            }

            public void AddParameter(string name, object val)
            {
                if (!parameters.ContainsKey(name))
                    parameters.Add(name, new List<object>());

                parameters[name].Add(val);

                lastAddedParameter = val;
            }
        }

   ///////////////////////////////////////////////////
   ///////////////////////////////////////////////////
   ///////////////////////////////////////////////////

        void copyExaminedKeywords(List<keywordTryingData> source, List<keywordTryingData> target)
        {
            foreach(keywordTryingData ktd in source)
            {
                keywordTryingData _ktd = new keywordTryingData(ktd, this);
                
                target.Add(_ktd);
            }              
        }

        List<keywordTryingData> TryIfIsKeywordLine(ParsingStack s)
        {     
            List <keywordTryingData> examinedKeywords;

            if (s.currentLineInfo.lineBeg >= text.Length)
                return null;

            if (!ZeroCodeUtil.TryStringMatch(s.zcurrentLineNoTabs, 0, dict.zCodeGraphVertexPrefix) 
                || !ZeroCodeUtil.TryStringEndMatch(s.zcurrentLineNoTabs, dict.zCodeGraphVertexSuffix))
            {
                string link;

                int tryPos = 0;

                _tryIsKeyword(s, "", s.currentLineInfo.lineBeg, s.currentLineInfo.lineBeg, 0, text.Length - 1, text.Length - 1, false, false, out examinedKeywords, out link, true, ref tryPos, false, null, null, "", false);

                if (examinedKeywords.Count() > 0)
                    return examinedKeywords;                
                return null;
            }
            else
                return null;
        }

        enum SpecialKeywordType {EmptyKeyword, NewVertexKeyword, LinkKeyword}

        IList<keywordTryingData> createSpecialKeyword(ParsingStack s, object value, int matchedOnPositionInText, SpecialKeywordType type, IList<IVertex> possible_newVertexKeyword, IList<IVertex> possible_emptyKeyword, IList<IVertex> possible_linkKeyword)
        {
            List<keywordTryingData> ktdListToReturn = new List<keywordTryingData>();

            IList<IVertex> toUseVertexList=null;

            switch (type)
            {
                case SpecialKeywordType.EmptyKeyword:                    
                     toUseVertexList = possible_emptyKeyword;                     
                    break;

                case SpecialKeywordType.NewVertexKeyword:                    
                    toUseVertexList = possible_newVertexKeyword;                     
                    break;

                case SpecialKeywordType.LinkKeyword:
                    toUseVertexList = possible_linkKeyword;
                    string rawLinkKeyword = value == null ? "" : value.ToString();
                    string normalizedLinkKeyword = ZeroCodeCommon.stringFromLinkKeywordString(dict, rawLinkKeyword);
                    value = new ToVertexMock(normalizedLinkKeyword,null);
                    break;
            }

            if (toUseVertexList == null)
                return ktdListToReturn;

            foreach(IVertex keywordVertex in toUseVertexList)
            {
                keywordTryingData ktd = new keywordTryingData(keywordVertex, this);

                ktd.matchedOnPositionInText = matchedOnPositionInText;

                List<object> l = new List<object>();
                l.Add(value);

                ktd.parameters.Add("value", l);

                ktdListToReturn.Add(ktd);
            }
            
            return ktdListToReturn;
        }

        class ParameterChache
        {
            public object Parameter = null;
            public int waitingUntilPositionInText = 0;
        }
       
        class tryIsKeyword_Parameters_IN
        {
            public ParsingStack s;
            public string LOGPREFIX;
            public int startPos;
            public int prev_startPos;
            public int isPrevStartPosSameAsStartPosParentCount;
            public int endPos;
            public int endPos_forAtomParts;
            public bool canStopByForAtomParts;
            public bool afterKeywordPartExist;
            public bool isTopLevelCall;            
            public bool lookForLocalRootOnly;
            public IVertex parentKeyword;
            public tryIsKeyword_Parameters_IN parentParams;
            public string keywordsFilter;
            public bool isSpaceNext;

            public tryIsKeyword_Parameters_IN(
                ParsingStack s,
                string _LOGPREFIX,
                int _startPos,
                int _prev_startPos,
                int _isPrevStartPosSameAsStartPosParentCount,
                int _endPos,
                int _endPos_forAtomParts,
                bool _canStopByForAtomParts,
                bool _afterKeywordPartExist,
                List<keywordTryingData> _examinedKeywords,
                string _link,
                bool _isTopLevelCall,
                int _newPos,
                bool _lookForLocalRootOnly,
                IVertex _parentKeyword,
                tryIsKeyword_Parameters_IN _parentParams,
                string _keywordsFilter,
                bool _isSpaceNext
                )
            {
                LOGPREFIX = _LOGPREFIX;
                startPos = _startPos;
                prev_startPos = _prev_startPos;
                isPrevStartPosSameAsStartPosParentCount = _isPrevStartPosSameAsStartPosParentCount;
                endPos = _endPos;
                endPos_forAtomParts = _endPos_forAtomParts;
                canStopByForAtomParts = _canStopByForAtomParts;
                afterKeywordPartExist = _afterKeywordPartExist;
                isTopLevelCall = _isTopLevelCall;
                lookForLocalRootOnly = _lookForLocalRootOnly;
                parentKeyword = _parentKeyword;
                parentParams = _parentParams;
                keywordsFilter = _keywordsFilter;
                isSpaceNext = _isSpaceNext;
            }

        }

        internal readonly struct TryIsKeywordMemoKey :
            IEquatable<TryIsKeywordMemoKey>
        {
            private readonly int startPos;
            private readonly int previousStartPos;
            private readonly int sameStartParentCount;
            private readonly int endPos;
            private readonly int atomPartsEndPos;
            private readonly bool canStopByAtomParts;
            private readonly bool hasPartAfterKeyword;
            private readonly bool isTopLevelCall;
            private readonly bool localRootOnly;
            private readonly IVertex parentKeyword;
            private readonly string keywordsFilter;
            private readonly bool isSpaceNext;

            internal TryIsKeywordMemoKey(
                int startPos,
                int previousStartPos,
                int sameStartParentCount,
                int endPos,
                int atomPartsEndPos,
                bool canStopByAtomParts,
                bool hasPartAfterKeyword,
                bool isTopLevelCall,
                bool localRootOnly,
                IVertex parentKeyword,
                string keywordsFilter,
                bool isSpaceNext)
            {
                this.startPos = startPos;
                this.previousStartPos =
                    previousStartPos;
                this.sameStartParentCount =
                    sameStartParentCount;
                this.endPos = endPos;
                this.atomPartsEndPos = atomPartsEndPos;
                this.canStopByAtomParts =
                    canStopByAtomParts;
                this.hasPartAfterKeyword =
                    hasPartAfterKeyword;
                this.isTopLevelCall = isTopLevelCall;
                this.localRootOnly = localRootOnly;
                this.parentKeyword = parentKeyword;
                this.keywordsFilter =
                    keywordsFilter ?? "";
                this.isSpaceNext = isSpaceNext;
            }

            public bool Equals(
                TryIsKeywordMemoKey other)
            {
                return startPos == other.startPos &&
                    previousStartPos ==
                        other.previousStartPos &&
                    sameStartParentCount ==
                        other.sameStartParentCount &&
                    endPos == other.endPos &&
                    atomPartsEndPos ==
                        other.atomPartsEndPos &&
                    canStopByAtomParts ==
                        other.canStopByAtomParts &&
                    hasPartAfterKeyword ==
                        other.hasPartAfterKeyword &&
                    isTopLevelCall ==
                        other.isTopLevelCall &&
                    localRootOnly ==
                        other.localRootOnly &&
                    ReferenceEquals(
                        parentKeyword,
                        other.parentKeyword) &&
                    string.Equals(
                        keywordsFilter,
                        other.keywordsFilter,
                        StringComparison.Ordinal) &&
                    isSpaceNext == other.isSpaceNext;
            }

            public override bool Equals(object obj)
            {
                return obj is
                    TryIsKeywordMemoKey other &&
                    Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int result = 37;
                    result = result * 397 + startPos;
                    result = result * 397 +
                        previousStartPos;
                    result = result * 397 +
                        sameStartParentCount;
                    result = result * 397 + endPos;
                    result = result * 397 +
                        atomPartsEndPos;
                    result = result * 397 +
                        canStopByAtomParts.GetHashCode();
                    result = result * 397 +
                        hasPartAfterKeyword.GetHashCode();
                    result = result * 397 +
                        isTopLevelCall.GetHashCode();
                    result = result * 397 +
                        localRootOnly.GetHashCode();
                    result = result * 397 +
                        GeneralUtil.GetHashCode(
                            parentKeyword);
                    result = result * 397 +
                        StringComparer.Ordinal.GetHashCode(
                            keywordsFilter);
                    result = result * 397 +
                        isSpaceNext.GetHashCode();
                    return result;
                }
            }
        }

        class tryIsKeyword_Parameters_OUT
        {
            public List<keywordTryingData> examinedKeywords;
            public string link;
            public int newPos;

            public tryIsKeyword_Parameters_OUT(
                List<keywordTryingData> _examinedKeywords,
                string _link,
                int _newPos
                )
            {                
                examinedKeywords = _examinedKeywords;
                link = _link;                
                newPos = _newPos;                
            }
        }

        Dictionary<TryIsKeywordMemoKey,
            tryIsKeyword_Parameters_OUT>
            params_IN_OUT_dictionary =
                new Dictionary<TryIsKeywordMemoKey,
                    tryIsKeyword_Parameters_OUT>();

        void _tryIsKeyword(ParsingStack s, 
            string LOGPREFIX, 
            int startPos, 
            int prev_startPos, 
            int isPrevStartPosSameAsStartPosParentCount, 
            int endPos, 
            int endPos_forAtomParts, 
            bool canStopByForAtomParts, 
            bool afterKeywordPartExist, 
            out List<keywordTryingData> examinedKeywords, 
            out string link, 
            bool isTopLevelCall, 
            ref int newPos, 
            bool lookForLocalRootOnly, 
            IVertex parentKeyword, 
            tryIsKeyword_Parameters_IN parentParams, 
            string keywordsFilter, 
            bool isSpaceNext)
        {
            //ZeroCodeCommon.testIfIsKeywordSubstring(0, "<<", dict.allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts, dict.allKeywordsSubstringsNegativeDictionary_witchoutLinkKeywordParts);
            tryIsKeyword_Parameters_IN parameters_IN = new tryIsKeyword_Parameters_IN(
                s,
                LOGPREFIX,
                startPos,
                prev_startPos,
                isPrevStartPosSameAsStartPosParentCount,
                endPos,
                endPos_forAtomParts,
                canStopByForAtomParts,
                afterKeywordPartExist,
                null,
                null,
                isTopLevelCall,
                newPos,
                lookForLocalRootOnly,
                parentKeyword,
                parentParams,
                keywordsFilter,
                isSpaceNext);
            var memoKey =
                new TryIsKeywordMemoKey(
                    startPos,
                    prev_startPos,
                    isPrevStartPosSameAsStartPosParentCount,
                    endPos,
                    endPos_forAtomParts,
                    canStopByForAtomParts,
                    afterKeywordPartExist,
                    isTopLevelCall,
                    lookForLocalRootOnly,
                    parentKeyword,
                    keywordsFilter,
                    isSpaceNext);

            tryIsKeyword_Parameters_OUT parameters_OUT;

            //MinusZero.Instance.Log(0, "_tryIfKeyword", LOGPREFIX + "RUN "+callParams.ToString());

            // PARAMS OPTIMISATION 
            if (params_IN_OUT_dictionary.TryGetValue(
                memoKey,
                out parameters_OUT))
            {
                examinedKeywords = parameters_OUT.examinedKeywords;
                link = parameters_OUT.link;
                newPos = parameters_OUT.newPos;

                if (examinedKeywords != null && examinedKeywords.Count > 0)
                    MoveParsingStackForwardToConsumedPosition(s, newPos);

                return;
            }

            //

            examinedKeywords = new List<keywordTryingData>();

            link = null;

            //

            if (s.currentLineInfo.IsLineEnd(startPos))
            { // the + 2 might be not needed, but who knows....
              //if (text[startPos] == '\r' || text[startPos] == '\n')
                newPos = s.currentLineInfo.lineEnd_NoTrim + 1;

                parameters_OUT = new tryIsKeyword_Parameters_OUT(examinedKeywords, link, newPos);

                params_IN_OUT_dictionary.Add(
                    memoKey,
                    parameters_OUT);

                return;
            }

            if (startPos == endPos_forAtomParts)
            {
                parameters_OUT = new tryIsKeyword_Parameters_OUT(examinedKeywords, link, newPos);

                params_IN_OUT_dictionary.Add(
                    memoKey,
                    parameters_OUT);

                return;
            }

            //

            bool isPrevStartPosSameAsStartPos = false;

            int isPrevStartPosSameAsStartPosThisCount = isPrevStartPosSameAsStartPosParentCount;

            int left=0;
            int right=-1;

            if (parentParams != null) {

                switch (L1009_left)
                {
                    case 0: left = startPos; break;
                    case 1: left = prev_startPos; break;
                    case 2: left = parentParams.startPos; break;
                    case 3: left = parentParams.prev_startPos; break;
                }

                switch (L1009_right)
                {
                    case 0: right = startPos; break;
                    case 1: right = prev_startPos; break;
                    case 2: right = parentParams.startPos; break;
                    case 3: right = parentParams.prev_startPos; break;
                }

                //if (startPos == prev_startPos)
                //if (prev_startPos == parentParams.prev_startPos)
                if(left == right)
                {
                    isPrevStartPosSameAsStartPos = true;
                    isPrevStartPosSameAsStartPosThisCount++;
                }
                else
                {
                    isPrevStartPosSameAsStartPosThisCount = 0;
                    s.sameStartPosKewords.Clear();
                }
            }            

            //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"BEG startPos:" + startPos + " prevSpos:"+prev_startPos+" same:"+isPrevStartPosSameAsStartPos+" endPos:" + endPos);

            int sPos = startPos;

            if (sPos == endPos)
            {
                parameters_OUT = new tryIsKeyword_Parameters_OUT(examinedKeywords, link, newPos);

                params_IN_OUT_dictionary.Add(
                    memoKey,
                    parameters_OUT);

                return;
            }

            bool shallProceed = true;

            int tryNewPos = 0;
            string tryLink = null;
            string trySpecialKeyword = null;
            //ParsingStack tryEmptyKeywordStack=null;
            int tryEmptyKeywordStack_LineNoMemory=-1;

            //

            SpecialKeywordType specialType = SpecialKeywordType.NewVertexKeyword; // got to intialize

            IList<IVertex> possible_emptyKeyworsByKeywordsFilter = new List<IVertex>(); 
            IList<IVertex> possible_newVertexKeywordsByKeywordsFilter = new List<IVertex>();
            IList<IVertex> possible_linkKeywordsByKeywordsFilter = new List<IVertex>();

            //

            int sPos_copy;

            bool _isLink = ZeroCodeCommon.isLinkString(dict, text, sPos);

            if (!ZeroCodeCommon.testIfIsKeywordSubstring(sPos, text, dict.allKeywordsSubstringsDictionary, null) || _isLink)
            {
                if (!isTopLevelCall && _isLink) // @
                {
                    ZeroCodeCommon.tryStringFromLinkString(dict, text, sPos, ref sPos, endPos_forAtomParts, dict.allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts);

                    string foundString = text.Substring(startPos, sPos - startPos);

                    tryLink = ZeroCodeCommon.stringFromLinkString(dict, foundString, false);

                    sPos_copy = sPos;
                }
                else
                {
                    trySpecialKeyword = ZeroCodeCommon.tryStringFromNewVertexString(dict, text, startPos, ref sPos);                    

                    if (trySpecialKeyword != null)
                    {
                        specialType = SpecialKeywordType.NewVertexKeyword;

                        sPos_copy = sPos;

                        sPos++; // hmmm ????
                    }
                    else
                    {
                        string foundString;
                        bool isLinkKeyword = false;

                        foundString = ZeroCodeCommon.tryEscapedLinkStringAndDeescape(dict, text, ref sPos);

                        if (foundString != null)
                        {
                            sPos_copy = sPos;

                        }else
                        {
                            isLinkKeyword = ZeroCodeCommon.isLinkKeywordString(dict, text, sPos);

                            bool isInEscape = false;

                            while (shallProceed)
                            {
                                sPos++;

                                if (isLinkKeyword)
                                {
                                    if (isInEscape == false && text[sPos] == dict.EscapedSequencePrefix)
                                    {
                                        isInEscape = true;
                                    }
                                    else if (isInEscape && text[sPos] == dict.EscapedSequenceSuffix)
                                        isInEscape = false;
                                }                                    

                                if (!isLinkKeyword && ZeroCodeCommon.testIfIsKeywordSubstring(sPos, text, dict.allKeywordsSubstringsDictionary_witchoutAlpha, null))
                                    shallProceed = false;

                                if (isLinkKeyword && !isInEscape && ZeroCodeCommon.testIfIsKeywordSubstring(sPos, text, dict.allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts, dict.allKeywordsSubstringsNegativeDictionary_witchoutLinkKeywordParts))
                                    shallProceed = false;

                                if (s.currentLineInfo.IsLineEnd(sPos))
                                { // the + 2 might be not needed, but who knows....
                                  //if (text[sPos] == '\r' || text[sPos] == '\n')

                                    //sPos = s.currentLineInfo.lineEnd_NoTrim + 1; // 20251015 THAT WAS and spaces & tabs at the end of line becomed 'X ||/t'

                                    sPos = s.currentLineInfo.lineEnd + 1; // now should be corrected

                                    shallProceed = false;
                                }

                                if (sPos == endPos_forAtomParts)
                                    shallProceed = false;
                            }

                            sPos_copy = sPos;

                            foundString = text.Substring(startPos, sPos - startPos);

                        }
                    
                        trySpecialKeyword = foundString;

                        if(isLinkKeyword)
                            specialType = SpecialKeywordType.LinkKeyword;
                        else
                            specialType = SpecialKeywordType.EmptyKeyword;

                        sPos++; // hmmm ????
                    }
                }
                //MinusZero.Instance.Log(0, "_tryIfKeyword:", LOGPREFIX + "conditions 0: TRY / sPos_copy:" + sPos_copy + " isPrevStartPosSameAsStartPos: " + isPrevStartPosSameAsStartPos);

                bool c1089 = false;

                if (l1089 == -1)
                {
                    if ((afterKeywordPartExist && sPos_copy == endPos_forAtomParts && isPrevStartPosSameAsStartPos && isPrevStartPosSameAsStartPosThisCount > 2)
                    || (!afterKeywordPartExist && (sPos == endPos_forAtomParts || isPrevStartPosSameAsStartPos)))
                        c1089 = true;
                }

                if(l1089 == 0)
                {
                    if (sPos == endPos_forAtomParts || (isPrevStartPosSameAsStartPos /*&& isPrevStartPosSameAsStartPosThisCount > 1*/))
                        c1089 = true;
                }

                if (l1089 > 0)
                {
                    if (sPos == endPos_forAtomParts || (isPrevStartPosSameAsStartPos && isPrevStartPosSameAsStartPosThisCount > l1089))
                        c1089 = true;
                }

                // !!!!!!!!!!!!!!!!!!!!!!! A or B ! YOU DECIDE. I do not know :)

                if (dict.emptyKeywordByGroups.ContainsKey(keywordsFilter))
                    possible_emptyKeyworsByKeywordsFilter = dict.emptyKeywordByGroups[keywordsFilter];                

                if (dict.newVertexKeywordByGroups.ContainsKey(keywordsFilter))
                    possible_newVertexKeywordsByKeywordsFilter = dict.newVertexKeywordByGroups[keywordsFilter];

                if (dict.linkKeywordByGroupsDictionary.ContainsKey(keywordsFilter))
                    possible_linkKeywordsByKeywordsFilter = dict.linkKeywordByGroupsDictionary[keywordsFilter];

                if (tryLink != null
                    || (c1089 && ((possible_emptyKeyworsByKeywordsFilter!=null || possible_newVertexKeywordsByKeywordsFilter!=null) && keywordsFilter!=""))
                    //_specialKeywordGroups_empty.Contains(keywordsFilter) // A
                    /*keywordsFilter=="Atom"*/) // B
                    //( (afterKeywordPartExist && sPos_copy == endPos_forAtomParts && isPrevStartPosSameAsStartPos)
                    //|| (!afterKeywordPartExist && (sPos == endPos_forAtomParts || isPrevStartPosSameAsStartPos)))
                    //( //(tryEmptyKeyword != null || lookForLocalRootOnly==false) &&
                    // ( sPos == endPos_forAtomParts || (isPrevStartPosSameAsStartPos /*&& isPrevStartPosSameAsStartPosThisCount > 1*/)) ) // !!!
                {             
                   // MinusZero.Instance.Log(0, "_tryIfKeyword", LOGPREFIX + "conditions 0: ENTER");

                    link = tryLink;

                    newPos = sPos;

                    if (trySpecialKeyword != null)
                    {
                        IList<keywordTryingData> ktdList = createSpecialKeyword(s, trySpecialKeyword, sPos - 1, specialType, possible_newVertexKeywordsByKeywordsFilter, possible_emptyKeyworsByKeywordsFilter, possible_linkKeywordsByKeywordsFilter);

                        keywordTryingData maxKtd = null;
                        int maxKtdNewPos = -1;

                        foreach (keywordTryingData ktd in ktdList)
                        {
                            // MIGHT BE NEEDED !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
                            //sPos = CheckIfThereIsSubTextAndProcessIt(s, endPos, null, ktd, sPos);

                            newPos = _tryIsNextLocalRootKeyword(s, LOGPREFIX, newPos, sPos, ktd, isSpaceNext);

                            if (maxKtd == null || newPos > maxKtdNewPos)
                            {
                                maxKtd = ktd;
                                maxKtdNewPos = newPos;
                            }
                        }

                        if (maxKtd != null)
                            examinedKeywords.Add(maxKtd);

                        //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "RETURN:" + trySpecialKeyword + " newPos:" + newPos);
                    }

                    parameters_OUT = new tryIsKeyword_Parameters_OUT(examinedKeywords, link, newPos);

                    params_IN_OUT_dictionary.Add(
                        memoKey,
                        parameters_OUT);

                    return;
                }
                else
                {
                    tryNewPos = sPos;

                    sPos = startPos;

                    if (trySpecialKeyword != null)
                    {
                        // SAVE LINE NO MEMORY

                        //tryEmptyKeywordStack = new ParsingStack(s); // COPY STACK
                        tryEmptyKeywordStack_LineNoMemory = s.lineNo - 1;
                        //
                    }
                }
                
            }

            // no infinite reccursion

            //string _s = "";
            //foreach (KeyValuePair<IVertex,int> v in s.sameStartPosKewords)
                //if(v!=null)
              //      _s += ", " + v.Key.Value+"["+v.Value+"]";

           // MinusZero.Instance.Log(0, "_tryIsKeyword", LOGPREFIX + "REKURSION " + _s);

            bool containsCondition = false;

            if (parentKeyword!=null && s.sameStartPosKewords.ContainsKey(parentKeyword))
            {
                if (s.sameStartPosKewords[parentKeyword] > l1149_dict)
                    containsCondition = true;
            }

           // if (isPrevStartPosSameAsStartPos && isPrevStartPosSameAsStartPosParentCount == 1)
            if((l1149_dict>-1 && containsCondition)
              //  || (l1149_parent>-1 && isPrevStartPosSameAsStartPos && isPrevStartPosSameAsStartPosThisCount > l1149_parent)
              || (keywordsFilter == "" && l1149_parent > -1 && isPrevStartPosSameAsStartPos && isPrevStartPosSameAsStartPosThisCount > l1149_parent)
              || (keywordsFilter != "" && l1149_parent > -1 && isPrevStartPosSameAsStartPos && isPrevStartPosSameAsStartPosThisCount > 2) // !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
              // MIGHT NEED TO MAKE THIS "2" BEING CONFIGURED BY keywordsFilter !!!!!!!!!!!!!!!!!!!!!!!!
                || keywordsFilter == "Atom") // here we also should use A ????? that is specialKeywordGroups_empty.Contains(keywordsFilter)
            { // do not want inifinite recursion
              // if(containsCondition)
              //     MinusZero.Instance.Log(0, "_tryIsKeyword", LOGPREFIX + "HARD RETURN PARENT "+ parentKeyword.Value);
              // else

                //MinusZero.Instance.Log(0, "_tryIsKeyword", LOGPREFIX + "HARD RETURN");

                parameters_OUT = new tryIsKeyword_Parameters_OUT(examinedKeywords, link, newPos);

                params_IN_OUT_dictionary.Add(
                    memoKey,
                    parameters_OUT);

                return;
            }
            else
            {
                if (parentKeyword != null)
                    if (s.sameStartPosKewords.ContainsKey(parentKeyword))
                        s.sameStartPosKewords[parentKeyword]++;
                    else
                        s.sameStartPosKewords.Add(parentKeyword,1);
            }

            // keyword

            if (lookForLocalRootOnly)
            {
                if (dict.examinedKeywords_StartInLocalRootOnly.ContainsKey(keywordsFilter))
                    copyExaminedKeywords(dict.examinedKeywords_StartInLocalRootOnly[keywordsFilter], examinedKeywords);
            }
            else
            {
                if (dict.examinedKeywords_All.ContainsKey(keywordsFilter))
                    copyExaminedKeywords(dict.examinedKeywords_All[keywordsFilter], examinedKeywords);
            }

            shallProceed = true;

            while (shallProceed)
            {
                List<keywordTryingData> newExaminedKeywords = new List<keywordTryingData>();

                foreach (keywordTryingData ktd in examinedKeywords)
                {
                    //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"*** "+ktd.keyword+" sPos:" + sPos + " waitingUntilPositionInText:" + ktd.waitingUntilPositionInText + " currentPositionInKeyword:" + ktd.currentPositionInKeyword + " state:"+ktd.state);

                    String keyword = (String)ktd.keywordVertex.Value;
                    
                    if (ktd.state == keywordTryingState.matched)
                    {// matched => matched
                        //if (sPos <= ktd.waitingUntilPositionInText)
                        {
                            newExaminedKeywords.Add(ktd);
                            //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"matched => matched");
                        }
                    }
                    else
                    {
                        // (any) => matched
                        if(ktd.keyword.Length == ktd.currentPositionInKeyword)
                        {
                            bool canDo = true;

                            if (ktd.state == keywordTryingState.waiting && sPos < ktd.waitingUntilPositionInText)
                                canDo = false;

                            if (canDo)
                            {
                                ktd.state = keywordTryingState.matched;
                                ktd.matchedOnPositionInText = sPos;

                                newExaminedKeywords.Add(ktd);
                                //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "(any) => matched");
                            }
                        }

                        // waiting => keywordCharacter
                        // waiting => waiting
                        if (ktd.state == keywordTryingState.waiting)
                        {
                            if (sPos == ktd.waitingUntilPositionInText)
                            {
                                //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"waiting => keywordCharacter sPos:" + sPos + " fiished waiting");
                                ktd.state = keywordTryingState.keywordCharacter; // waiting => keywordCharacter
                            }
                            else
                            {
                                //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"waiting => waiting sPos:" + sPos + " waiting "+text[sPos]);
                                newExaminedKeywords.Add(ktd);  // waiting => waiting
                            }
                        }

                        // keywordCharacter => parameter
                        // keywordCharacter => keywordCharacer
                        if(ktd.state== keywordTryingState.keywordCharacter)
                        {
                            // keywordCharacter => parameter
                            if(ktd.currentPositionInKeyword_isParameterMatch(s, sPos))
                            {
                                ktd.PrepareParameterAndAfterParameterString(sPos);
                            }
                            else
                                // keywordCharacter => keywordCharacer
                                if ( ktd.currentPositionCharacter_isCharacterMatch(s, sPos) )
                                {
                                    if (ktd.keyword[0] == dict.CodeGraphLinkPrefix && text.Length >= sPos && text[sPos + 1] != dict.CodeGraphLinkPrefix)
                                    {
                                        // XXX
                                        // this is @ but not @@
                                    }
                                    else
                                    {
                                        ktd.currentPositionInKeyword_Increase(sPos);

                                        newExaminedKeywords.Add(ktd);
                                    //    MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "sPos:" + sPos + " keywordCharacter -> keywordCharacter");
                                    }
                                }
                                else
                                {
                                  //  MinusZero.Instance.Log(0, "_tryIsKeyword", LOGPREFIX+"sPos:" + sPos + "***OUT OF*** keywordCharacter match");
                                }
                        }                    
                    }
                }

                Dictionary<string, ParameterChache> ParameterChache = new Dictionary<string, ParameterChache>();

                // check if anything fits info keyword parameters
                foreach (keywordTryingData ktd in examinedKeywords)
                    if (ktd.state == keywordTryingState.parameter)
                    {
                        int sPox_memory_if_parameterNotFound = sPos;

                        while (text[sPos] == ' ') // spaces handling
                            sPos++;

                        bool chacheHit = false;

                        object foundParameter = null;

                        string paramFilterName = getKewordFilterFromParamName(ktd.currentlyProcessedParameterName);

                        if (ParameterChache.ContainsKey(paramFilterName))
                        {
                            chacheHit = true;

                            foundParameter = ParameterChache[paramFilterName].Parameter;
                            ktd.waitingUntilPositionInText = ParameterChache[paramFilterName].waitingUntilPositionInText;
                        }

                        if (!chacheHit) 
                        {
                            int isTryKeyword_endPos = endPos_forAtomParts;

                            bool _afterKeywordPartExist = false;

                            //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"TRY for parameter:" +ktd.currentlyProcessedParameterName+" for keyword:" + ktd.keyword + " afterParameterString:" + ktd.afterParameterString + "| ("+sPos+","+endPos+")");

                            bool _isSpaceNext = false;

                            if (ktd.afterParameterString != "")
                            {
                                if (ktd.afterParameterString.Length > 0 && ktd.afterParameterString[0] == ' ')
                                    _isSpaceNext = true;

                                int sPosAfterParameter = ZeroCodeUtil.GetNextMatch(ztext, sPos, ktd.zafterParameterString);

                              //  MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"sPosAfterParameter:" + sPosAfterParameter+ " for afterParameterString:"+ktd.afterParameterString);

                                if (sPosAfterParameter != -1
                                    && ((sPosAfterParameter < endPos) || (endPos == 0)))
                                {
                                    isTryKeyword_endPos = sPosAfterParameter;
                                    _afterKeywordPartExist = true;
                                }
                                else
                                    isTryKeyword_endPos = -1; // do not search; this keyword does not fit in text
                            }

                            //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"isTryKeyword_endPos:" + isTryKeyword_endPos);

                            if (isTryKeyword_endPos != -1)
                            {
                                List<keywordTryingData> foundKeywords = null;
                                string foundLink = null;
                                int _newPos = 0;

                              //  MinusZero.Instance.Log(1, LOGPREFIX+"_tryIsKeyword", "will run _tryIs for:"+ ktd.currentlyProcessedParameterName);

                                // NEW STACK

                                ParsingStack newStack = new ParsingStack(s);

                                s = newStack;

                                s.can_initialize_memory_tabCount = true;

                                //

                                //MinusZero.Instance.Log(0, "_tryIfKeyword", LOGPREFIX + "_tryIsCall / " + ktd.currentlyProcessedParameterName + " / " + ktd.keywordVertex.Value);

                                //MinusZero.Instance.Log(-1, "_tryIfKeyword", LOGPREFIX + sPos + " " + ktd.keywordVertex.Value + ktd.currentlyProcessedParameterName);
                                // int modified_isPrevStartPosSameAsStartPosThisCount = isPrevStartPosSameAsStartPosThisCount;

                                // if (sPos != startPos)
                                //  modified_isPrevStartPosSameAsStartPosThisCount = 0;

                                // XXX

                                bool _canStopByForAtomParts = false;
                                if (dict.keywordInfoDict[ktd.keywordVertex].NonSelfRecursiveParameters)
                                    _canStopByForAtomParts = true;

                                _tryIsKeyword(s, LOGPREFIX + "    ", sPos, startPos, isPrevStartPosSameAsStartPosThisCount, endPos, isTryKeyword_endPos, _canStopByForAtomParts, _afterKeywordPartExist, out foundKeywords, out foundLink, false, ref _newPos, false, ktd.keywordVertex, parameters_IN, paramFilterName, _isSpaceNext);

                                // BACK TO OLD STACK

                                s = s.parentStack;

                                //
                              
                                if (foundLink != null)
                                {
                                    ktd.waitingUntilPositionInText = _newPos;

                                    foundParameter = new ToVertexMock(foundLink, null);
     
                                  //  MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "FOUND PARAMETER LINK:" + foundParameter.ToString() + " waitUntil:" + ktd.waitingUntilPositionInText);
                                }

                                if (foundKeywords.Count() > 0)
                                {
                                    ktd.waitingUntilPositionInText = _newPos - 1;

                                    foundParameter = foundKeywords[0];

                                    //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "FOUND PARAMETER KEYWORDS:" + foundParameter.ToString() + " waitUntil:" + ktd.waitingUntilPositionInText);

                                    if (foundKeywords.Count() > 1)
                                    {
                                        int x = 0; // HOW IS THAT
                                    }
                                }
                            }
                        }

                        if (foundParameter != null)
                        {
                            if (!chacheHit)
                            {
                                ParameterChache p = new ParameterChache();

                                p.Parameter = foundParameter;
                                p.waitingUntilPositionInText = ktd.waitingUntilPositionInText;

                                ParameterChache.Add(paramFilterName, p);
                            }

                            ktd.AddParameter(ktd.currentlyProcessedParameterName, foundParameter);

                            //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "sub add:" + ktd.currentlyProcessedParameterName + " foundParameter:" + foundParameter);

                            //if (foundParameter is keywordTryingData)
                              //  MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + ((keywordTryingData)foundParameter).keyword);

                            newExaminedKeywords.Add(ktd);
                        }
                        else
                            sPos = sPox_memory_if_parameterNotFound;

                        ktd.state = keywordTryingState.waiting;
                    }

                examinedKeywords = newExaminedKeywords;

                // check how many matched

                int matchedKeywords = 0;

                foreach (keywordTryingData ktd in examinedKeywords)
                {
                   // MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "check ktd.state:"+ktd.state);
                    if (ktd.state == keywordTryingState.matched)
                        matchedKeywords++;
                }

               // MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "matchedKeywords:"+matchedKeywords);

                if (matchedKeywords == examinedKeywords.Count && matchedKeywords >= 1)
                {
                    shallProceed = false;
                    //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "SHALPROCEED FALSE only matched");
                }

                if (canStopByForAtomParts && sPos == endPos_forAtomParts)
                {
                    shallProceed = false; // end of this part of text
                }

                if (sPos == endPos )
                {
                    shallProceed = false; // end of this part of text
                    //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"SHALPROCEED FALSE end of this part of text");
                }

                //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "%%% " + text[sPos] + " shallProceed:" + shallProceed + " t1:" + (sPos + 1 < endPos) + " t2: " + s.currentLineInfo.IsLineEnd(sPos + 1));

                if (shallProceed)
                {
                    sPos = SubAndChildCheckAndProcess(s, endPos, examinedKeywords, null, sPos, parentKeyword);

                    if (s.currentLineInfo.IsLineEnd(sPos)) // NEW LINE
                    //if (text[sPos] == '\r')
                    {
                        sPos = s.currentLineInfo.lineEnd_NoTrim + 1;

                        bool anyKeywordMatched = false;
                        bool anyKeywordContinuesOnNextLine = false;

                        foreach (keywordTryingData ktd in examinedKeywords)
                        {
                            if (ktd.state == keywordTryingState.matched)
                                anyKeywordMatched = true;

                            if (ktd.NextPatternCharacterIsNewline())
                                anyKeywordContinuesOnNextLine = true;
                        }

                        // A finished single-line keyword must not abandon a block that still owes \r\n}.
                        // Only local-root walks (the block itself) keep going; a top-level line stays the keyword that already matched.
                        if (anyKeywordMatched && !(lookForLocalRootOnly && anyKeywordContinuesOnNextLine))
                        {
                            shallProceed = false; // end of line and one of keywords matched
                            //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "SHALPROCEED FALSE end of line and one of keywords matched");
                        }

                        if (shallProceed) // jump to next line
                        {
                            if (s.can_initialize_memory_tabCount)
                            {
                                s.memory_tabCount = s.currentLineInfo.tabCount;
                                s.can_initialize_memory_tabCount = false;
                            }

                            //

                            sPos++;

                            newExaminedKeywords = new List<keywordTryingData>();

                            foreach (keywordTryingData ktd in examinedKeywords)
                            {
                                if (ktd.state == keywordTryingState.matched)
                                {
                                    newExaminedKeywords.Add(ktd);
                                    continue;
                                }

                                if (ktd.state == keywordTryingState.keywordCharacter &&
                                    ktd.currentPositionCharacter_isCharacterMatch(s, sPos))
                                {
                                    ktd.currentPositionInKeyword_Increase(sPos);

                                    newExaminedKeywords.Add(ktd);
                                }

                                if (ktd.state == keywordTryingState.waiting &&
                                    sPos <= ktd.waitingUntilPositionInText)
                                    newExaminedKeywords.Add(ktd);
                            }

                            examinedKeywords = newExaminedKeywords;

                            shallProceed = s.parseNextLine();

                            if (shallProceed)
                                sPos = s.currentLineInfo.getPosWithParentTabsTrimmed(s) - 1;
                        }
                    }

                    if (examinedKeywords.Count == 0)
                    {
                        shallProceed = false; // no keyword found
                        //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "SHALPROCEED FALSE  no keyword found");
                    }
                }

                // ++

                sPos++;

                if (s.currentLineInfo.IsLineEnd(sPos))
                    sPos = s.currentLineInfo.lineEnd_NoTrim + 1;

                //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX + "sPos++ " + sPos);

            }

            // out of shallProced

            s.memory_tabCount = -1;
            s.can_initialize_memory_tabCount = true;

            // copy only matched and of maxMatchedOnPositionText

            if (examinedKeywords.Count > 0)
            {
                int maxMatchedOnPositionInText = examinedKeywords.Max(m => m.matchedOnPositionInText);

                examinedKeywords = examinedKeywords.Where(m => m.state == keywordTryingState.matched
                    && m.matchedOnPositionInText == maxMatchedOnPositionInText).ToList();

                keywordTryingData maxKtd = null;
                int maxKtdSpos = -1;

                if (examinedKeywords.Count > 0)
                {
                    int savedSpos = sPos;

                    foreach(keywordTryingData ktd in examinedKeywords)
                    {
                        if (ktd.matchedOnPositionInText <= s.currentLineInfo.lineEnd)
                        {
                            // MIGHT BE NEEDED !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
                            //sPos = CheckIfThereIsSubTextAndProcessIt(s, endPos, null, ktd, sPos);

                            sPos = _tryIsNextLocalRootKeyword(s, LOGPREFIX, savedSpos, ktd.matchedOnPositionInText + 1, ktd, isSpaceNext);
                        }

                        if(maxKtd == null || sPos > maxKtdSpos)
                        {
                            maxKtd = ktd;
                            maxKtdSpos = sPos;
                        }
                    }

                    List<keywordTryingData> c = examinedKeywords;

                    examinedKeywords = new List<keywordTryingData>();
                    examinedKeywords.Add(maxKtd);
                }
                //

            }

            // if no keywords found, we can use tryNewVertex/tryLink, that are:
            // - filling needed space
            // - endPos==0 => needed space not defined 

            if (examinedKeywords.Count == 0)
            {
                link = tryLink;

                newPos = tryNewPos;

                if (trySpecialKeyword != null)
                {
                    IList<keywordTryingData> ktdList = createSpecialKeyword(s, trySpecialKeyword, tryNewPos - 1,  specialType, possible_newVertexKeywordsByKeywordsFilter, possible_emptyKeyworsByKeywordsFilter, possible_linkKeywordsByKeywordsFilter);

                    keywordTryingData maxKtd = null;
                    int maxKtdNewPos = -1;

                    if (ktdList.Count > 0) // not sure if we have to, but to act as old code
                    {
                        // ParsingStack copy = s; // ?????

                        //s = tryEmptyKeywordStack; // THIS DOES NOT WORK // GET THE STACK FROM COPY

                        s.lineNo = tryEmptyKeywordStack_LineNoMemory;
                        s.parseNextLine();
                    }

                    foreach (keywordTryingData ktd in ktdList)
                    {                                                
                        int _newPos = SubAndChildCheckAndProcess(s, endPos, null, ktd, newPos - 2, parentKeyword);

                        if (_newPos > newPos - 2)
                            newPos = _newPos + 2;

                        newPos = _tryIsNextLocalRootKeyword(s, LOGPREFIX, newPos, newPos, ktd, isSpaceNext);

                        if (maxKtd == null || newPos > maxKtdNewPos)
                        {
                            maxKtd = ktd;
                            maxKtdNewPos = newPos;
                        }
                    }

                    if (maxKtd != null)
                        examinedKeywords.Add(maxKtd);                    
                }
            } else
                newPos = sPos;

            parameters_OUT = new tryIsKeyword_Parameters_OUT(examinedKeywords, link, newPos);

            if (!params_IN_OUT_dictionary.ContainsKey(
                memoKey))
                params_IN_OUT_dictionary.Add(
                    memoKey,
                    parameters_OUT);

            //MinusZero.Instance.Log(1, "_tryIsKeyword", LOGPREFIX+"END link:"+link+" keywordsCount:"+examinedKeywords.Count);

            //log_keywords(examinedKeywords, 0, LOGPREFIX);
        }

        private int SubAndChildCheckAndProcess(ParsingStack s, int endPos, List<keywordTryingData> examinedKeywords, keywordTryingData _ktd, int sPos, IVertex parentKeyword)
        {
            int outPos = CheckIfThereIsSubTextAndProcessIt(s, endPos, examinedKeywords, _ktd, sPos);

            if (outPos == sPos)
                return CheckIfInsideKeywordAndIfThereIsChildTextAndProcessIt(s, endPos, examinedKeywords, _ktd, sPos, parentKeyword);
            else
                return outPos;
        }

        private int CheckIfThereIsSubTextAndProcessIt(ParsingStack s, int endPos, List<keywordTryingData> examinedKeywords, keywordTryingData _ktd, int sPos)
        {
            if (examinedKeywords == null)
            {
                examinedKeywords = new List<keywordTryingData>();
                examinedKeywords.Add(_ktd);
            }

            if (sPos + 1 < endPos && s.currentLineInfo.IsLineEnd(sPos + 1)) // SUB TEXT
                                                                            //if(sPos + 1 < endPos && text[sPos + 1] == '\r')
            {
                int nextLineWithSameTabCount = s.getNextLineWithSameTabCount();

                if (nextLineWithSameTabCount != -1 && lineInfoList[nextLineWithSameTabCount].startsWithLineContinuation)
                {
                    foreach (keywordTryingData ktd in examinedKeywords)
                    {
                        TextRange subText = new TextRange();
                        subText.begLine = s.lineNo + 1;
                        subText.endLine = nextLineWithSameTabCount - 1;

                        bool canAddRange = true;

                        foreach (KeyValuePair<object, TextRange> kvp in s.subTextRanges)
                            if (kvp.Key is keywordTryingData)
                                if (kvp.Value.begLine == subText.begLine && checkIfKtdContainsKtdAsAParent(ktd, (keywordTryingData)kvp.Key))
                                    canAddRange = false;

                        if (subText.begLine > subText.endLine)
                            canAddRange = false;

                        if (canAddRange)
                            if (ktd.lastAddedParameter == null || ktd.isCurrentlyProcessedSubParameter)
                            {
                                subText.isNonParameterRange = true;
                                s.subTextRanges.Add(ktd, subText);
                            }
                            else
                                if (!s.subTextRanges.ContainsKey(ktd.lastAddedParameter))
                            {
                                // MinusZero.Instance.Log(-1, "XXX", ((keywordTryingData)ktd.lastAddedParameter).keyword);
                                s.subTextRanges.Add(ktd.lastAddedParameter, subText);
                            }
                    }

                    s.goToLine(nextLineWithSameTabCount);

                    foreach (keywordTryingData ktd in examinedKeywords)
                        if (ktd.state == keywordTryingState.waiting && ktd.waitingUntilPositionInText == sPos + 1)
                            ktd.state = keywordTryingState.keywordCharacter;

                    sPos = s.currentLineInfo.lineBeg;
                }
            }

            return sPos;
        }

        private int CheckIfInsideKeywordAndIfThereIsChildTextAndProcessIt(ParsingStack s, int endPos, List<keywordTryingData> examinedKeywords, keywordTryingData _ktd, int sPos, IVertex parentKeyword)
        {
            if (parentKeyword == null || !dict.keywordInfoDict[parentKeyword].hasCRLF)
                return sPos;

            int lineBeg = lineInfoList[s.lineNo].lineBeg;
            int lineEnd = lineInfoList[s.lineNo].lineEnd;
            string lineText = "";

            if (lineBeg >= 0 && lineEnd >= lineBeg && lineEnd < text.Length)
                lineText = text.Substring(lineBeg, lineEnd - lineBeg + 1);

            if (LineContainsUnescapedCrlfOperator(lineText, dict.CRLFoperator))
                return sPos; // XXX bit hacky but no better idea

            if (examinedKeywords == null)
            {
                examinedKeywords = new List<keywordTryingData>();
                examinedKeywords.Add(_ktd);
            }

            if (sPos + 1 < endPos && s.currentLineInfo.IsLineEnd(sPos + 1))
            {
                int nextLineLessTabCount = s.getNextLineWithLessTabCountIfNextLineHasMoreTabCount();

                if (nextLineLessTabCount != -1 && nextLineLessTabCount > s.lineNo + 1 && !lineInfoList[nextLineLessTabCount].startsWithLineContinuation)
                {
                    bool rangeAdded = false;

                    foreach (keywordTryingData ktd in examinedKeywords)
                    if(!dict.keywordInfoDict[ktd.keywordVertex].hasCRLF)
                    {
                        TextRange subText = new TextRange();
                        subText.begLine = s.lineNo + 1;
                        subText.endLine = nextLineLessTabCount - 1;

                        bool canAddRange = true;

                        foreach (KeyValuePair<object, TextRange> kvp in s.subTextRanges)
                            if (kvp.Key is keywordTryingData)
                                if (kvp.Value.begLine == subText.begLine && checkIfKtdContainsKtdAsAParent(ktd, (keywordTryingData)kvp.Key))
                                    canAddRange = false;

                        if (subText.begLine > subText.endLine)
                            canAddRange = false;

                        if (canAddRange)
                        {
                            rangeAdded = true;
                            s.subTextRanges.Add(ktd, subText);
                        }
                    }

                    if (rangeAdded)
                    {
                        s.goToLine(nextLineLessTabCount - 1);

                        sPos = s.currentLineInfo.lineEnd; // XXX migh need correction
                                                          //s.currentLineInfo.lineBeg - 4;
                    }
                }
            }

            return sPos;
        }

        string getKewordFilterFromParamName(string s)
        {
            int p = s.LastIndexOf('_');

            if (p == -1 || p==s.Length-1)
                return "";

            return s.Substring(p + 1);
        }

        bool checkIfKtdContainsKtdAsAParent(keywordTryingData test, keywordTryingData child)
        {
            if (test == child)
                return true;

            foreach (List<object> l in test.parameters.Values)
                foreach(object o in l)
                if (o is keywordTryingData)
                    if (checkIfKtdContainsKtdAsAParent((keywordTryingData)o, child))
                        return true;

            return false;
        }

        private int _tryIsNextLocalRootKeyword(ParsingStack s, string LOGPREFIX, int newPos, int sPos, keywordTryingData ktd, bool isSpaceNext)
        {
            if(!dict.keywordInfoDict[ktd.keywordVertex].HasLocalRoot)
                return newPos;

            string keywordsFilter = "";

            //MinusZero.Instance.Log(-1, "_tryIsKeyword", LOGPREFIX + "_tryIsNextLocalRootKeyword");

            KeywordInfo ki = dict.keywordInfoDict[ktd.keywordVertex];

            if (ki.LocalRootKeywordsGroup != null)
                keywordsFilter = ki.LocalRootKeywordsGroup;

            if (!isSpaceNext)
                while (text[sPos - 1] == ' ') // spaces handling
                    sPos++; // NO WAY !!!!!!!!!!!!!!!!!!! this will stuck @b in function "A" @b, so thats why I added !isSpaceNext

            //
            List<keywordTryingData> _examinedKeywords = new List<keywordTryingData>();

            string _link;

            int _tryPos = 0;

            // NEW STACK 

            // DO NO NEED THIS NOW !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

            //ParsingStack newStack = new ParsingStack(s);

            //s = newStack;

            //s.can_initialize_memory_tabCount = true;

            //

            //_tryIsKeyword(s, LOGPREFIX + "    ", sPos - 1, -1, 0, text.Length - 1, text.Length - 1, false, out _examinedKeywords, out _link, true, ref _tryPos, true, null, null, getKewordFilterFromParamName(ktd.currentlyProcessedParameterName));

            _tryIsKeyword(s, LOGPREFIX + "    ", sPos - 1, -1, 0, text.Length - 1, text.Length - 1, false, false, out _examinedKeywords, out _link, true, ref _tryPos, true, null, null, keywordsFilter, isSpaceNext);

            // BACK TO OLD STACK

            //s = s.parentStack;

            //

            if (_examinedKeywords.Count > 0)
            {
                ktd.LocalRootNext = _examinedKeywords[0];

                if(_examinedKeywords.Count > 1)
                {
                    int x = 0;
                }

                newPos = _tryPos;
            }

            return newPos;
        }

        IVertex AddKeywordVertex(ParsingStack s, IVertex parent, keywordTryingData ktd)
        {
            return _AddKeywordVertex(s, parent, ktd, ktd.keywordVertex, null, 0, null);
        }

        void AddKeywordVertex_AddVertex(ParsingStack s, IVertex baseVertex, IEdge metaEdge, IVertex meta, object val, ref IVertex nv, keywordTryingData ktd, IEdge parentMetaEdge)
        {
            if (ZeroCodeUtil.IsDoubleDolarMeta(metaEdge))
                return;            

            //if (GeneralUtil.CompareStrings("$$LocalRoot", metaEdge.Meta.Value)
            //|| GeneralUtil.CompareStrings("$$StartInLocalRoot", metaEdge.Meta.Value)
            //|| GeneralUtil.CompareStrings("$$KeywordGroup", metaEdge.Meta.Value))
            //  return;

            if (parentMetaEdge != null
                //&& parentMetaEdge.To.Get(false, "$$LocalRoot:") != null
                && GraphUtil.GetQueryOutFirst(parentMetaEdge.To, "$$LocalRoot", null) != null
                && GeneralUtil.CompareStrings("(?<ANY>)", meta))
            {
                if (val != null && !GeneralUtil.CompareStrings("", val))
                    baseVertex.Value = val;

                nv = baseVertex;
            }
            else
            {

                bool doAdd = false;

                //if (metaEdge.To.Get(false, "$$LocalRoot:") != null) {
                if (GraphUtil.GetQueryOutFirst(metaEdge.To, "$$LocalRoot", null) != null)
                {
                    if (ktd.LocalRootNext != null)
                        doAdd = true;
                }
                else
                    doAdd = true;

                if (doAdd)
                {
                    if (val == MinusZero.Instance.Empty)
                    //if (val.ToString() == "$Empty") // XXX ???
                        nv = AddEdge(s, baseVertex, meta, MinusZero.Instance.Empty).To;
                    else
                    {
                        nv = AddVertex(s, baseVertex, meta, val);                        

                        if(val.ToString()!="$Empty")
                            lastAddedVertex = nv;
                    }
                }                
            }

            tryLocalRootAdd(s, metaEdge, nv, ktd);
        }

        private void tryLocalRootAdd(ParsingStack s, IEdge metaEdge, IVertex nv, keywordTryingData ktd)
        {
            //if (metaEdge.To.Get(false, "$$LocalRoot:") != null && ktd.LocalRootNext != null)
            if (GraphUtil.GetQueryOutFirst(metaEdge.To, "$$LocalRoot", null) != null && ktd.LocalRootNext != null)
            {
                _AddKeywordVertex(s, nv, ktd.LocalRootNext, ktd.LocalRootNext.keywordVertex, null, 0, metaEdge);

                ktd.LocalRootNext = null; // XXX this is hack not to add local root again
            }
        }

        IEdge AddKeywordVertex_AddEdge(ParsingStack s, IVertex baseVertex, IEdge edgeForMeta, IVertex meta, IVertex to)
        {
            return AddEdge(s, baseVertex, meta, to);
        }

        bool IsVertexKeywordManyRoot(IVertex v)
        {
            if (GraphUtil.GetQueryOutFirst(v, "$$KeywordManyRoot", null) != null)
                return true;

            return false;
        }

        bool IsVertexParentKeywordManyRoot(IVertex v)
        {
            foreach (IEdge e in v.InEdgesRaw)
                if (GraphUtil.GetQueryOutFirst(e.From, "$$KeywordManyRoot", null) != null)
                    return true;

            return false;
        }

        IVertex _AddKeywordVertex(ParsingStack s, IVertex parent, keywordTryingData ktd, IVertex keywordAddingVertex, IVertex useMetaWhenANY, int subCount, IEdge parentMetaEdge)
        {                        
            IVertex nv=null;

            int min_subCount = 0;
            int max_subCount = 0;

            if (subCount != 0)
            {
                min_subCount = subCount;
                max_subCount = subCount;
            }

            foreach (IEdge _e in keywordAddingVertex) {
                IEdge e = _e;
                //if (e.To.Get(false, @"$$KeywordManyRoot:") != null)
                //if (GraphUtil.GetQueryOutFirst(e.To, "$$KeywordManyRoot", null) != null)
                if(IsVertexKeywordManyRoot(e.To))
                {
                    min_subCount = 0;
                    max_subCount = ktd.multiParameterCount - 1;
                }
                else if (IsVertexParentKeywordManyRoot(e.To))
                {
                    min_subCount = subCount; // XXX
                    max_subCount = subCount;
                }
                else
                {
                    min_subCount = 0; // XXX
                    max_subCount = 0;
                }

                for (int cnt_subCount = min_subCount; cnt_subCount <= max_subCount; cnt_subCount++)
                {
                    if (GeneralUtil.CompareStrings(e.Meta, "$$KeywordManyRoot"))
                        continue;

                    IVertex meta = e.Meta;

                    if ((string)e.Meta.Value == "(?<ANY>)" && useMetaWhenANY != null)
                    {
                        meta = useMetaWhenANY;
                        e = new EasyEdge(e.From, meta, e.To);                        
                    }

                    if ((string)e.Meta.Value == "(?<LAST>)")
                    {
                        meta = lastAddedVertex;
                        e = new EasyEdge(e.From, meta, e.To);
                    }

                    if (VertexOperations.IsLink_OldVersion(e))
                    {
                        if (ZeroCodeUtil.TryStringMatch((string)e.To.Value, 0, "(?<"))
                        {
                            string name = GeneralUtil.GetRegexpEXTRACT((string)e.To.Value, Regex.Escape("(?<") + "(?<EXTRACT>.*)" + Regex.Escape(">)"));

                            List<object> subs = ktd.parameters[name];

                            object sub = subs[cnt_subCount];

                            if (sub is string)
                                AddKeywordVertex_AddVertex(s, parent, e, meta, sub, ref nv, ktd, parentMetaEdge); // was marked: ERROR. why?? 

                            if (sub is ToVertexMock)                            
                                nv = AddKeywordVertex_AddEdge(s, parent, e, meta, (IVertex)sub).To;                                

                            if (sub is keywordTryingData)                            
                                nv = _AddKeywordVertex(s, parent, (keywordTryingData)sub, ((keywordTryingData)sub).keywordVertex, meta, 0, null); // cnt_subCount);                                                            
                        }
                        else                            
                            nv = AddKeywordVertex_AddEdge(s, parent, e, meta, e.To).To;
                            
                        }
                    else
                    {
                        if (ZeroCodeUtil.TryStringMatch((string)e.To.Value, 0, "(?<"))
                        {
                            string name = GeneralUtil.GetRegexpEXTRACT((string)e.To.Value, Regex.Escape("(?<") + "(?<EXTRACT>.*)" + Regex.Escape(">)"));

                            List<object> subs;
                            object sub;

                            if (name == "ANY")
                                sub = "";
                            else
                            {
                                subs = ktd.parameters[name];
                                sub = subs[cnt_subCount];
                            }

                            if (sub is string)
                                AddKeywordVertex_AddVertex(s, parent, e, meta, sub, ref nv, ktd, parentMetaEdge);

                            if (sub is ToVertexMock)                            
                                nv = AddKeywordVertex_AddEdge(s, parent, e, meta, (IVertex)sub).To;                                

                            if (sub is keywordTryingData)             
                                nv = _AddKeywordVertex(s, parent, (keywordTryingData)sub, ((keywordTryingData)sub).keywordVertex, meta, 0, null);// cnt_subCount);                            

                            tryLocalRootAdd(s, e, nv, ktd);
                        }
                        else
                            //AddKeywordVertex_AddVertex(s, parent, e, meta, e.To, ref nv, ktd, parentMetaEdge);                            
                            AddKeywordVertex_AddVertex(s, parent, e, meta, e.To.Value, ref nv, ktd, parentMetaEdge);

                        TextRange subText = null;

                        if (s.subTextRanges.ContainsKey(ktd) && nv != null)
                        {
                            subText = s.subTextRanges[ktd];
                            s.subTextRanges.Remove(ktd);
                            //if (subText.isNonParameterRange) // do not need this, but who knows
                            //ProcessTextPart(nv, subText.begLine, subText.endLine);
                            //else                            
                        }

                        _AddKeywordVertex(s, nv, ktd, e.To, null, cnt_subCount, null); // XXX maybe this should go after textranges

                        if (subText != null)
                            specialAddingTextPartHack(nv, subText);
                    }
                }
            }

            return nv;
        }

        private void specialAddingTextPartHack(IVertex nv, TextRange subText)
        {
            ParsingStack stack;

            ProcessTextPart(nv, subText.begLine - 1, subText.endLine, out stack);

            int count = nv.OutEdges.Count;

            IEdge lastEdge = nv.OutEdges[count - 1];

            foreach (IEdge e in lastEdge.To)
                if((count--)<=1)
                    RememberTextualChildEdge(nv, nv.AddEdge(e.Meta, e.To));

            nv.DeleteEdge(lastEdge);
        }
        
        int getDoubleColonPos(string s)
        {
            return s.IndexOf("::");            
        }        

        ///

        public class LineInfo
        {
            public int tabCount;
            public bool startsWithLineContinuation;
            public int lineBeg;
            public int lineEnd;

            public int lineBeg_NoTrim;
            public int lineEnd_NoTrim;
            public bool isEmpty;

            public int getPosWithParentTabsTrimmed(ParsingStack stack)
            {
                return lineBeg_NoTrim + stack.memory_tabCount;
            }
            public bool IsLineEnd(int pos)
            {
                if (pos == lineEnd + 1 /*|| pos == lineEnd + 2*/
                    || pos == lineEnd_NoTrim + 1 /*|| pos == lineEnd_NoTrim + 2*/)
                    return true;

                return false;
            }
        }

        ///

        public void prepareLineInfoList()
        {
            lineInfoList = new List<LineInfo>();

            int p = 0;

            while (true)
            {
                LineInfo li = new LineInfo();

                int lineEndWithoutTrim, next;

                if (ZeroCodeUtil.IsCRorLF(text[p]))
                {
                    li.lineBeg = p;
                    li.lineEnd = p;
                    li.lineBeg_NoTrim = p;
                    li.lineEnd_NoTrim = p;
                    li.tabCount = 0;
                    li.startsWithLineContinuation = false;
                    li.isEmpty = true;

                    next = p;
                }
                else
                {
                    lineEndWithoutTrim = ZeroCodeUtil.GetNextCRLF(text, p) - 1;

                    if (lineEndWithoutTrim == -1)
                        return;

                    li.tabCount = 0;

                    li.lineBeg_NoTrim = p;

                    while (text[p] == '\t')
                    {
                        li.tabCount++;
                        p++;
                    }

                    int lineBegWithoutTrim = p;

                    li.lineBeg = ZeroCodeUtil.TrimRight(text, lineBegWithoutTrim);
                    li.lineEnd = ZeroCodeUtil.TrimLeft(text, lineEndWithoutTrim);

                    li.lineEnd_NoTrim = lineEndWithoutTrim;

                    if (text[li.lineBeg] == dict.LineContinuationPrefix)
                        li.startsWithLineContinuation = true;

                    li.isEmpty = true;
                    for (int x = li.lineBeg; x <= li.lineEnd; x++)
                        if (text[x] != ' ' || text[x] != '\t')
                        {
                            li.isEmpty = false;                            
                            break;
                        }

                    if (li.isEmpty == true)
                        li.tabCount = 0;

                    if (li.lineEnd < li.lineBeg)
                    {
                        li.isEmpty = true;
                        next = lineEndWithoutTrim + 1;
                    }
                    else
                        next = lineEndWithoutTrim + 1;
                }

                lineInfoList.Add(li);

                next++;

                if (next + 1 >= text.Length)
                    return;

                if (ZeroCodeUtil.IsCRorLF(text[next]))
                    next++;

                if (next >= text.Length)
                    return;

                p = next;
            }
        }

        static bool CanHangNewLine(IVertex vertex)
        {
            return vertex != null && !(vertex is ToVertexMock);
        }

        void AddNewLines(ParsingStack s)
        {
            if (s.newLineCount != 0)
            {
                IVertex toAdd = null;

                /*if (s.lastAddedVertexParent != null) // WAS
                    toAdd = s.lastAddedVertexParent;
                else if(s.lastAddedVertex != null)
                    toAdd = s.lastAddedVertex;*/

                // ToVertexMock has no (IStore) constructor. AddVertexAndReturnEdge
                // would throw MissingMethodException. A link line keeps lineRoot null
                // and hangs $NewLine on the real parent, as before.
                if (CanHangNewLine(s.lineRootVertex))
                    toAdd = s.lineRootVertex;
                else if (CanHangNewLine(s.lastAddedVertex))
                    toAdd = s.lastAddedVertex;
                else if (CanHangNewLine(s.lastAddedVertexParent))
                    toAdd = s.lastAddedVertexParent;

                if (toAdd != null)
                    for (int x = 0; x < s.newLineCount; x++)
                        RememberTextualChildEdge(toAdd, toAdd.AddVertexAndReturnEdge(NewLine_meta, ""));

                s.newLineCount = 0;
            }  
        }

        IVertex AddVertex(ParsingStack s, IVertex baseVertex, IVertex meta, object val)
        {
            s.lastAddedVertexParent = baseVertex;

            if (meta != null && GeneralUtil.CompareStrings("(?<ANY>)", meta.Value))
                meta = MinusZero.Instance.Empty;

            if (baseVertex is ToVertexMock)
                return null;

            IEdge newEdge = baseVertex.AddVertexAndReturnEdge(meta, val);
            RememberTextualChildEdge(baseVertex, newEdge);

            s.lastAddedVertex = newEdge.To;

            if (s.lineRootVertex == null && baseVertex == s.lineParent && CanHangNewLine(newEdge.To))
                s.lineRootVertex = newEdge.To;

            return s.lastAddedVertex;
        }

        IEdge AddEdge(ParsingStack s, IVertex baseVertex, IVertex meta, IVertex to)
        {
            s.lastAddedVertexParent = baseVertex;
            s.lastAddedVertex = null;

            if (meta != null && GeneralUtil.CompareStrings("(?<ANY>)", meta.Value))
                meta = MinusZero.Instance.Empty;                        

            IEdge newEdge = baseVertex.AddEdge(meta, to);
            RememberTextualChildEdge(baseVertex, newEdge);

            if (s.lineRootVertex == null && baseVertex == s.lineParent && CanHangNewLine(newEdge.To))
                s.lineRootVertex = newEdge.To;

            return newEdge;
        }        

        IVertex ProcessLine(ParsingStack s, IVertex _baseVertex)
        {
            AddNewLines(s);

            s.lineParent = _baseVertex;
            s.lineRootVertex = null;

            s.LocalRoot = null;

            List<keywordTryingData> examinedKeywords = TryIfIsKeywordLine(s);

            if (examinedKeywords != null)
            {
                if (examinedKeywords.Count > 1)
                {
                    int x = 0; // HOW IS THAT
                }

                keywordTryingData chosenKeyword = examinedKeywords[0];

                return AddKeywordVertex(s, _baseVertex, chosenKeyword);
            }
            else
            {
                if (s.currentLineNoTabs.Length == 0)
                    return null;

                if (s.currentLineNoTabs[0] != dict.CodeGraphVertexPrefix[0]
                    || s.currentLineNoTabs[s.currentLineNoTabs.Length - 1] != dict.CodeGraphVertexSuffix[0])
                {
                    AddError(s.lineNo, "SYNTAX ERROR");

                    return AddVertex(s, _baseVertex, null, "SYNTAX ERROR");
                }

                string currentLineInner = s.currentLineNoTabs.Substring(dict.CodeGraphVertexPrefix.Length,
                    s.currentLineNoTabs.Length - dict.CodeGraphVertexPrefix.Length - dict.CodeGraphVertexSuffix.Length);

                int doubleColonPos = getDoubleColonPos(currentLineInner);

                if (doubleColonPos == -1) // no meta (before ::)
                {
                    string afterColon = currentLineInner.Trim();

                    if (afterColon.Length == 0)
                        return AddEdge(s, _baseVertex, null, processLink("", _baseVertex)).To;

                    if (afterColon[0] == dict.NewVertexPrefix) // if is new value
                        return AddVertex(s, _baseVertex, null, ZeroCodeCommon.stringFromNewVertexString(dict, afterColon));

                    //return AddEdge(s, _baseVertex, null, processLink(ZeroCodeCommon.stringFromLinkString(afterColon, true), _baseVertex)).To;
                    return AddEdge(s, _baseVertex, null, processLink(ZeroCodeCommon.stringFromLinkString(dict, afterColon, false), _baseVertex)).To; // XXX we want cvtq linx in <> with @
                }
                else
                {
                    string beforeColon = currentLineInner.Substring(0, doubleColonPos).Trim();

                    string afterColon = currentLineInner.Substring(doubleColonPos + 2, currentLineInner.Length - doubleColonPos - 2).Trim();

                    IVertex meta = processLink(ZeroCodeCommon.stringFromLinkString(dict, beforeColon, false), _baseVertex);

                    if (afterColon.Length > 0 && afterColon[0] == dict.NewVertexPrefix) // if is new value
                        return AddVertex(s, _baseVertex, meta, ZeroCodeCommon.stringFromNewVertexString(dict, afterColon));

                    //return AddEdge(s, _baseVertex, meta, processLink(ZeroCodeCommon.stringFromLinkString(afterColon, true), _baseVertex)).To;
                    return AddEdge(s, _baseVertex, meta, processLink(ZeroCodeCommon.stringFromLinkString(dict, afterColon, false), _baseVertex)).To; // XXX we want cvtq linx in <> with @
                }
            }
        }

        IVertex Process_reccurent(ParsingStack s, IVertex _baseVertex)
        {
            IVertex errors = null;

            IVertex prevVertex = ProcessLine(s, _baseVertex);

            while (s.parseNextLine())
            {
                if (s.parseRecurrentReturnNo > 0)
                {
                    s.parseRecurrentReturnNo--;
                    s.skipParse = true;
                    return errors;
                }

                int thisTabCount = s.getThisTabCount();
                int prevTabCount = s.getPrevTabCount();

                if (s.parseRecurrentReturnNo == 0)
                {
                    s.parseRecurrentReturnNo = -1;
                    prevTabCount = thisTabCount - 1; // need to simulate
                }

                if (thisTabCount > prevTabCount)
                {
                    Process_reccurent(s, prevVertex);

                    continue;
                }

                if (thisTabCount == prevTabCount)
                    prevVertex = ProcessLine(s, _baseVertex);

                if (thisTabCount < prevTabCount)
                {
                    s.skipParse = true;

                    s.parseRecurrentReturnNo = prevTabCount - thisTabCount;

                    return errors;
                }
            }

            return errors;
        }

        private IVertex ProcessTextPart(IVertex baseVertex, int begLine, int endLine, out ParsingStack stack)
        {
            stack = new ParsingStack(this, null, begLine, endLine);

            stack.parseNextLine();

            IVertex errors = Process_reccurent(stack, baseVertex);

            AddNewLines(stack);

            return errors;
        }

        public IVertex ParserAutoTestProcess(IVertex _baseVertex, string _text, int _l1089, int _1149_dict, int _1149_parent, int _l1009_left, int _l1009_right)
        {
            this.l1089 = _l1089;
            this.l1149_dict = _1149_dict;
            this.l1149_parent = _1149_parent;

            this.L1009_left = _l1009_left;
            this.L1009_right = _l1009_right;

            IEdge baseEdge_new;
            return Process(new EdgeBase(null, null, _baseVertex), _text, CodeRepresentationEnum.VertexAndManyLines, out baseEdge_new);
        }

        private bool ProcessToVertexMocksToLinks_Delegate(IEdge edge)
        {
            if(edge.Meta is ToVertexMock || edge.To is ToVertexMock)
            {
                IVertex metaVertex = edge.Meta;

                IVertex toVertex = edge.To;

                string metaLink =
                    (metaVertex as ToVertexMock)?.mockData?.ToString();
                string toLink =
                    (toVertex as ToVertexMock)?.mockData?.ToString();

                if (metaVertex is ToVertexMock)
                    metaVertex = ToVertexMock2VertexByLinkString((ToVertexMock)metaVertex);

                if (toVertex is ToVertexMock targetMock)
                {
                    IVertex declaredTarget = IsImportTargetEdge(edge.From, metaVertex)
                        ? ResolveImportDeclarationTarget(toLink)
                        : null;
                    toVertex = IsUnresolvedImportTarget(declaredTarget)
                        ? ToVertexMock2VertexByLinkString(targetMock)
                        : declaredTarget;
                }

                IEdge newEdge = edge.From.AddEdge(metaVertex, toVertex);

                bool toIsRetryableStoreLink =
                    IsRetryableStoreLink(toLink);
                bool metaIsRetryableStoreLink =
                    IsRetryableStoreLink(metaLink);

                if (toVertex == MinusZero.Instance.Empty &&
                    !string.IsNullOrEmpty(toLink) &&
                    (toIsRetryableStoreLink ||
                        HasUnresolvedParentType(edge.From)))
                    AddDeferredVertexLinkResolution(
                        newEdge,
                        toLink,
                        false);

                if (metaVertex != null &&
                    !string.IsNullOrEmpty(metaLink) &&
                    ((metaVertex == MinusZero.Instance.Empty &&
                        metaIsRetryableStoreLink) ||
                        (!metaIsRetryableStoreLink &&
                            HasUnresolvedParentType(edge.From))))
                    AddDeferredVertexLinkResolution(
                        newEdge,
                        metaLink,
                        true);

                ReplaceRememberedTextualChildEdge(edge.From, edge, newEdge);
                edge.From.DeleteEdge(edge);

                return true;
            }

            return false;
        }

        private void ProcessToVertexMocksToLinks()
        {
            while (GraphUtil.DeepIterator_OldVersion(parseRoot, this.ProcessToVertexMocksToLinks_Delegate, true, true, false).FirstOrDefault() != null)
            {
                // isSingleResult stops after the first repin, before its children are visited.
                // Restart on the live graph. Textual order is restored once after the resolution round.
            }
        }

        static bool NoCodeViewProcessReEnter = false; // in the parseRoot.AddVertexAndReturnEdge(codeViewMetaEdge, "view trigger"); processing there is 
        // reccurent String2ZeroCodeGraphProcessing call that we need to avoid. this is ok as the expressions are simple and do not need CodeViewProcess()

        private void CodeViewProcess()
        {
            if (NoCodeViewProcessReEnter)
                return;

            NoCodeViewProcessReEnter = true;           

            IVertex codeViewMetaEdge = GraphUtil.GetQueryOutFirst(FormalTextLanguage, "FormalTextLanguageView", "ZeroCodeView");

            if (codeViewMetaEdge != null)
            {
                IEdge codeViewEdge = parseRoot.AddVertexAndReturnEdge(codeViewMetaEdge, "view trigger");
                parseRoot.DeleteEdge(codeViewEdge);
            }

            NoCodeViewProcessReEnter = false;
        }

        IEnumerable<IVertex> SubGraphPreProcessing;

        // Association vertices reached by one link hop from the pre-parse subgraph.
        // Input and Output sit on an Association edge, which IsLink treats as a link.
        HashSet<IVertex> oldLinkTargetVertices;

        HashSet<IVertex> newParsedGraphVertices;

        bool newParsedGraphVerticesReady;

        IVertex parseRoot;

        void GestSubGraphPreProcessing()
        {
            SubGraphPreProcessing = GraphUtil.GetSubGraphWithoutLinksAsList(baseVertex);
            oldLinkTargetVertices = CollectOneHopLinkTargets(SubGraphPreProcessing);
            newParsedGraphVertices = null;
            newParsedGraphVerticesReady = false;
        }

        // Keyword tables and default imports cache vertices from Base and ZeroUML.
        // After those graphs are replaced, later parses must rebuild the cache.
        void InvalidateLanguageDictionariesAfterReparse()
        {
            if (OldSubGraphVertexCount() <= 1 || dict?.FormalTextLanguageVertex == null)
                return;

            IVertex languageVertex = dict.FormalTextLanguageVertex;
            DictionariesForFormalTextLanguageFactory.Evict(languageVertex);
            DictionariesForFormalTextLanguageFactoryFast.Evict(languageVertex);
            Text2GraphProcessingCompiled.Invalidate(languageVertex);
            dict = DictionariesForFormalTextLanguageFactory.Get(languageVertex);
            RefreshCachedMetaVertices();
            ZeroCodeEngine.InvalidateGenerators();
        }

        internal static void RefreshCachedMetaVertices()
        {
            IVertex baseMeta = GraphUtil.GetQueryOutFirst(
                MinusZero.Instance.Root,
                null,
                "System")
                ?.Get(false, @"Meta\Base");
            IVertex vertexMeta = GraphUtil.GetQueryOutFirst(baseMeta, null, "Vertex");

            smb = baseMeta;
            NewLine_meta = GraphUtil.GetQueryOutFirst(baseMeta, null, "$NewLine");

            if (vertexMeta == null)
                return;

            MinusZero.Instance.Inherits = GraphUtil.GetQueryOutFirst(vertexMeta, null, "$Inherits");
            MinusZero.Instance.StackFrameInherits = GraphUtil.GetQueryOutFirst(vertexMeta, null, "$StackFrameInherits");
            MinusZero.Instance.EdgeTarget = GraphUtil.GetQueryOutFirst(vertexMeta, null, "$EdgeTarget");
            MinusZero.Instance.Is = GraphUtil.GetQueryOutFirst(vertexMeta, null, "$Is");
            MinusZero.Instance.IsAggregation = GraphUtil.GetQueryOutFirst(vertexMeta, null, "$IsAggregation");
        }

        void LogZeroTypesReparseDiagnostics(string stage, IVertex errors)
        {
            if (baseVertex == null || !GeneralUtil.CompareStrings(baseVertex, "ZeroTypes"))
                return;

            int errorCount = 0;
            if (errors?.OutEdgesRaw != null)
                errorCount = errors.OutEdgesRaw.Count;

            IVertex liveString = GraphUtil.GetQueryOutFirst(baseVertex, null, "String");
            IVertex liveVertexType = GraphUtil.GetQueryOutFirst(baseVertex, null, "VertexType");
            IVertex liveEdge = GraphUtil.GetQueryOutFirst(baseVertex, null, "Edge");
            IVertex liveFrom = GraphUtil.GetQueryOutFirst(liveEdge, null, "From");
            IVertex liveException = GraphUtil.GetQueryOutFirst(baseVertex, null, "Exception");
            IVertex getOutEdges = GraphUtil.GetQueryOutFirst(
                GraphUtil.GetQueryOutFirst(
                    GraphUtil.GetQueryOutFirst(baseVertex, null, "ExecutionFlow"),
                    null,
                    "VertexEval"),
                null,
                "GetOutEdges");
            IVertex output = GraphUtil.GetQueryOutFirst(getOutEdges, "Output", null);
            IVertex outputTarget = GraphUtil.GetQueryOutFirst(output, "$VertexTarget", null);
            if (outputTarget == null)
                outputTarget = GraphUtil.GetQueryOutFirst(output, "$EdgeTarget", null);

            HashSet<IVertex> reachable = new HashSet<IVertex>(
                GraphUtil.GetSubGraphWithoutLinksAsList(MinusZero.Instance.Root),
                ReferenceEqualityComparer.Instance);

            int dangling = 0;
            foreach (IVertex vertex in GraphUtil.GetSubGraphWithoutLinksAsList(baseVertex))
            {
                if (vertex?.OutEdgesRaw == null)
                    continue;
                foreach (IEdge edge in vertex.OutEdgesRaw)
                {
                    if (edge?.Meta != null &&
                        edge.Meta != MinusZero.Instance.Empty &&
                        !reachable.Contains(edge.Meta))
                        dangling++;
                    if (edge?.To != null &&
                        edge.To != MinusZero.Instance.Empty &&
                        !reachable.Contains(edge.To))
                        dangling++;
                }
            }

            IVertex language = dict?.FormalTextLanguageVertex;
            IVertex defaultImports = GraphUtil.GetQueryOutFirst(language, "DefaultImports", null);
            bool importZeroTypesLive = false;
            bool importExecutionFlowLive = false;
            if (defaultImports?.OutEdgesRaw != null)
            {
                foreach (IEdge importEdge in defaultImports.OutEdgesRaw)
                {
                    if (importEdge?.To == null)
                        continue;
                    if (GeneralUtil.CompareStrings(importEdge.To, "ZeroTypes"))
                        importZeroTypesLive = ReferenceEquals(importEdge.To, baseVertex);
                    if (GeneralUtil.CompareStrings(importEdge.To, "ExecutionFlow"))
                        importExecutionFlowLive = reachable.Contains(importEdge.To);
                }
            }

            bool fromInSubgraph = false;
            if (liveFrom != null && SubGraphPreProcessing != null)
            {
                foreach (IVertex subgraphVertex in SubGraphPreProcessing)
                    if (object.ReferenceEquals(subgraphVertex, liveFrom))
                    {
                        fromInSubgraph = true;
                        break;
                    }
            }

            MinusZero.Instance.Log(
                1,
                "ZeroTypesReparse",
                stage +
                " errors=" + errorCount +
                " subgraph=" + OldSubGraphVertexCount() +
                " fromInSubgraph=" + fromInSubgraph +
                " stringLive=" + (liveString != null && reachable.Contains(liveString)) +
                " vertexTypeLive=" + (liveVertexType != null && reachable.Contains(liveVertexType)) +
                " edgeFromLive=" + (liveFrom != null && reachable.Contains(liveFrom)) +
                " exceptionLive=" + (liveException != null && reachable.Contains(liveException)) +
                " outputTarget=" + GraphUtil.GetStringValue(outputTarget) +
                " outputTargetLive=" + (outputTarget != null && reachable.Contains(outputTarget)) +
                " importZeroTypesLive=" + importZeroTypesLive +
                " importExecutionFlowLive=" + importExecutionFlowLive +
                " dangling=" + dangling +
                " cachedFromSame=" + ReferenceEquals(m0.ZeroTypes.Edge.From_meta, liveFrom));

            if (errors?.OutEdgesRaw != null)
            {
                int logged = 0;
                foreach (IEdge errorEdge in errors.OutEdgesRaw)
                {
                    if (logged >= 8)
                        break;
                    IVertex what = GraphUtil.GetQueryOutFirst(errorEdge.To, "What", null);
                    IVertex where = GraphUtil.GetQueryOutFirst(errorEdge.To, "Where", null);
                    MinusZero.Instance.Log(
                        1,
                        "ZeroTypesReparse",
                        stage + " error where=" + GraphUtil.GetStringValue(where) +
                        " what=" + GraphUtil.GetStringValue(what));
                    logged++;
                }
            }
        }

        int OldSubGraphVertexCount()
        {
            if (SubGraphPreProcessing == null)
                return 0;

            int count = 0;
            foreach (IVertex vertex in SubGraphPreProcessing)
                if (vertex != null)
                    count++;

            return count;
        }

        // Reparse keeps the old subgraph attached until replacement. Imports then
        // bind metas such as $EdgeTarget to those old vertices. Map them onto the
        // newly parsed equivalents before the old subgraph is deleted.
        void RetargetSelfMetaLinksInNewGraph()
        {
            if (OldSubGraphVertexCount() <= 1 || parseRoot == null)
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

        static IEdge ReplaceOutgoingEdgePreservingIndex(
            IEdge edge,
            IVertex meta,
            IVertex to)
        {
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
                return null;

            IEdge replaced = from.AddEdge(meta, to);
            int lastIndex = outEdges.Count - 1;

            if (index >= 0 &&
                index < lastIndex &&
                outEdges is ExtandableList<IEdge> extensibleOutEdges)
                extensibleOutEdges.MoveItemWithoutCallbacks(lastIndex, index);

            return replaced;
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

        void MoveInEdgesComingFromOutsideOfSubGraphToParseRoot()
        {
            RememberNewParsedGraphVertices();

            List<IVertex> visited = new List<IVertex>();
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
            List<IVertex> visited,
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

            if(found == null)
            {
                // we can have some additonal logic in case we have not found the proper edge (for exmaple there might be some name change)
                // BUT
                // as for now the recommended way of changeing vertex value (atefact name) is string visualiser and not code generation / parsing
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
            if (edge == null || edge.From == null)
                return OutgoingEdgeRetargetResult.Skipped;

            IVertex from = edge.From;
            IList<IEdge> outEdges = from.OutEdgesRaw;

            if (outEdges == null)
                return OutgoingEdgeRetargetResult.Skipped;

            int index = OutgoingEdgeIndex(from, edge);
            int countBeforeDelete = outEdges.Count;

            from.DeleteEdge(edge);

            if (outEdges.Count == countBeforeDelete)
                return OutgoingEdgeRetargetResult.DeleteDidNotRemoveEdge;

            from.AddEdge(meta, to);

            int lastIndex = outEdges.Count - 1;

            if (index >= 0 &&
                index < lastIndex &&
                outEdges is ExtandableList<IEdge> extensibleOutEdges)
                extensibleOutEdges.MoveItemWithoutCallbacks(lastIndex, index);

            return OutgoingEdgeRetargetResult.Retargeted;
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
                        if (outgoingEdge.Meta == e.Meta && outgoingEdge.To == e.To) // no to create non exising edge XXX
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
            //IVertex smz = MinusZero.Instance.Root.Get(false, @"System\Meta\ZeroTypes");

            IVertex System = GraphUtil.GetQueryOutFirst(MinusZero.Instance.Root, null, "System");
            IVertex Meta = GraphUtil.GetQueryOutFirst(System, null, "Meta");
            IVertex smz = GraphUtil.GetQueryOutFirst(Meta, null, "ZeroTypes");

            //IVertex error = VertexOperations.AddInstance(errorList, smz.Get(false, "Exception"));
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
            
            foreach(List<IEdge> edgesList in toDelete)
                foreach(IEdge e in edgesList)
                    if (e?.From != null &&
                        (object.ReferenceEquals(e.From, baseVertex) ||
                         !IsVertexOwnedFromOutsideParseSubgraph(e.From)))
                        e.From.DeleteEdge(e);
        }

        void MoveAllParseRootEdgesToBaseVertex()
        {
            if (parseRoot.OutEdges.Count == 0)
                return;

            object firstValue = parseRoot.FirstOrDefault().To.Value;

            foreach(IEdge e in parseRoot.FirstOrDefault().To.ToList())
            {
                baseVertex.AddEdge(e.Meta, e.To);

                e.From.DeleteEdge(e);
            }

            GraphUtil.DeleteEdgeByMeta(baseVertex, "$ParseRoot");

            baseVertex.Value = firstValue;
        }

        //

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
                    if (ee.Meta == e.Meta && ee.To == e.To) // no to create non exising edge XXX
                    {
                        e.From.AddEdge(toVertex, e.To);
                        e.From.DeleteEdge(e);
                    }
            }
        }
        
        // used by ZeroUML diagram representation
        public IVertex Process_EdgeOneLine(IEdge _baseEdge, string _text, out IEdge rootEdge_new)
        {
            ImportScope scope = CaptureImports(_baseEdge);

            string vertexAndManyLines = MinusZero.Instance.DefaultFormalTextGenerator.Generate(_baseEdge, CodeRepresentationEnum.EdgeAndManyLines);

            MultiLineString mls = new MultiLineString(vertexAndManyLines);

            mls.Lines[1] = _text + "\r\n";

            return ProcessEdgeAndManyLines(_baseEdge, mls.ToString(), scope, out rootEdge_new);
        }

        // used by ZeroUML diagram representation
        public IVertex Process_LinearizedManyLines(IEdge _baseEdge, string _text, out IEdge rootEdge_new)
        {
            processBaseEdgeTo = _baseEdge.To;
            ImportScope scope = CaptureImports(_baseEdge);

            MultiLineString mls = new MultiLineString(_text);

            mls.AddLeftTab(1);
            mls.InsertEmptyLineBeforeLineNo(1);
            mls.Lines[1] = "\"\"\r\n";

            //

            IEdge _baseEdge_parentEdge = m0.MinusZero.Instance.CreateTempEdge();

            _baseEdge_parentEdge.To.AddEdge(_baseEdge.Meta, _baseEdge.To);

            //

            IVertex returnedVertex = ProcessVertexAndManyLines(
                _baseEdge_parentEdge, mls.ToString(), scope, linearizedImports: true);

            IEdge parsedRootEdge = _baseEdge_parentEdge.To.First();

            if (_baseEdge.Meta == MinusZero.Instance.Empty)
                rootEdge_new = parsedRootEdge;
            else
                rootEdge_new = _baseEdge.From.AddEdge(_baseEdge.Meta, parsedRootEdge.To);
            
            //

            _baseEdge.From.DeleteEdge(_baseEdge);

            //MoveInEdgesFromOneVertexToAnother(_baseEdge.To, rootEdge_new.To);

            //

            return returnedVertex;
        }

        // used by ZeroUML diagram representation
        public IVertex Process_EdgeAndManyLines(IEdge _baseEdge, string _text, out IEdge rootEdge_new)
        {
            ImportScope scope = CaptureImports(_baseEdge);
            return ProcessEdgeAndManyLines(_baseEdge, _text, scope, out rootEdge_new);
        }

        private IVertex ProcessEdgeAndManyLines(IEdge _baseEdge, string _text, ImportScope scope, out IEdge rootEdge_new)
        {
            processBaseEdgeTo = _baseEdge.To;

            MultiLineString mls = new MultiLineString(_text);

            mls.AddLeftTab(1);
            mls.InsertEmptyLineBeforeLineNo(1);
            mls.Lines[1] = "\"\"\r\n";

            //

            IEdge parentEdge = m0.MinusZero.Instance.CreateTempEdge();

            parentEdge.To.AddEdge(_baseEdge.Meta, _baseEdge.To);

            //

            // The synthetic parent adds a tab above the original edge and its body.
            IVertex returnedVertex = ProcessVertexAndManyLines(parentEdge, mls.ToString(), scope, importIndent: 2);

            rootEdge_new = parentEdge.To.OutEdges.FirstOrDefault();

            MoveInEdgesFromOneVertexToAnother(_baseEdge, rootEdge_new);

            return returnedVertex;
        }

        public IVertex Process_VertexAndManyLines(IEdge _baseEdge, string _text)
        {
            processBaseEdgeTo = _baseEdge.To;
            ImportScope scope = CaptureImports(_baseEdge);
            return ProcessVertexAndManyLines(_baseEdge, _text, scope);
        }

        private IVertex ProcessVertexAndManyLines(IEdge _baseEdge, string _text, ImportScope scope,
            int importIndent = 1, bool linearizedImports = false)
        {
            ZeroCodeUtil.ClearZeroCodeUtilDicionaries();

            baseVertex = _baseEdge.To;

            errorList = MinusZero.Instance.CreateTempVertex();
            ResetTextualChildrenOrder();

            GestSubGraphPreProcessing();

            text = _text + "\r\n"; // for regexpes
            ztext = new zstring(text);

            prepareLineInfoList();

            // A linearized fragment can contain one explicit root with a body, or
            // several sibling entries under the synthetic parent.
            if (linearizedImports && lineInfoList.Count(line =>
                !line.isEmpty && !line.startsWithLineContinuation && line.tabCount == 1) == 1 &&
                lineInfoList.Any(line => !line.isEmpty && !line.startsWithLineContinuation && line.tabCount == 2))
                importIndent = 2;

            PrepareImportList(scope, importIndent);
            ResolveDeferredVertexLinks();

            GraphUtil.DeleteEdgeByMeta(baseVertex, "$ParseRoot");
            GraphUtil.DeleteEdgeByMeta(baseVertex, "$ParseArtefacts");

            //parseRoot = baseVertex.AddVertex(MinusZero.Instance.Root.Get(false, @"System\Meta\Base\$ParseRoot"),"");

            IVertex System = GraphUtil.GetQueryOutFirst(MinusZero.Instance.Root, null, "System");

            IVertex Meta = GraphUtil.GetQueryOutFirst(System, null, "Meta");
            IVertex Base = GraphUtil.GetQueryOutFirst(Meta, null, "Base");

            IVertex _parseRoot = GraphUtil.GetQueryOutFirst(Base, null, "$ParseRoot");

            parseRoot = baseVertex.AddVertex(_parseRoot, "");

            ParsingStack stack;

            ProcessTextPart(parseRoot, 0, lineInfoList.Count - 1, out stack);

            if (errorList.Count() == 0)
            {
                if (stack.lineNo > 0)
                    CodeViewProcess();

                RestoreOutgoingEdgesToTextualOrder();

                ResolvePendingImportsAfterParse();

                ProcessToVertexMocksToLinks();
                ResolveDeferredVertexLinks();
                RestoreOutgoingEdgesToTextualOrder();
                RetargetSelfMetaLinksInNewGraph();
                LogZeroTypesReparseDiagnostics("original-after-retarget", errorList);

                MoveInEdgesComingFromOutsideOfSubGraphToParseRoot();

                MoveTriggersToParseRoot();

                DeleteAllEdgesFromBaseVertex();

                MoveAllParseRootEdgesToBaseVertex();
                InvalidateLanguageDictionariesAfterReparse();
                LogZeroTypesReparseDiagnostics("original-after-replace", errorList);
            }
            else
            {
                //baseVertex.AddEdge(MinusZero.Instance.Root.Get(false, @"System\Meta\Base\$ParseArtefacts"), errorList);

                IVertex ParseArtefacts = GraphUtil.GetQueryOutFirst(Base, null, "$ParseArtefacts");
                baseVertex.AddEdge(ParseArtefacts, errorList);
                LogZeroTypesReparseDiagnostics("original-parse-errors", errorList);
            }

            return errorList;
        }

        // used by ZeroUML diagram representation
        public IVertex Process_ManyLinesExcludingParent(IEdge _baseEdge, string _text)
        {
            processBaseEdgeTo = _baseEdge.To;
            ImportScope scope = CaptureImports(_baseEdge);

            IEdge nextEdge = GraphUtil.GetQueryOutFirstEdge(_baseEdge.To, "Next", null);

            if (nextEdge != null)
                _baseEdge.To.DeleteEdge(nextEdge);
                
            //

            string firstLine = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
                _baseEdge,
                CodeRepresentationEnum.EdgeOneLine);

            MultiLineString mls = new MultiLineString(_text);

            mls.AddLeftTab(1);
            mls.InsertEmptyLineBeforeLineNo(1);
            mls.Lines[1] = firstLine + "\r\n";

            //

            IEdge _baseEdge_parentEdge = m0.MinusZero.Instance.CreateTempEdge();

            _baseEdge_parentEdge.To.AddEdge(null, _baseEdge.To);

            //

            IVertex returnedVertex = ProcessVertexAndManyLines(_baseEdge, mls.ToString(), scope);

            if (nextEdge != null)
                _baseEdge.To.AddEdge(nextEdge.Meta, nextEdge.To);

            return returnedVertex;
        }

        private ImportScope CaptureImports(IEdge originalEdge) =>
            ImportScope.Capture(dict, originalEdge.To, includeOrigin: false, restrictToLanguageMetas: true);

        public IVertex Process(IEdge _baseEdge, string _text, CodeRepresentationEnum codeRepresentation, out IEdge rootEdge_new)
        {
            rootEdge_new = null;
            processBaseEdgeTo = _baseEdge.To;

            try
            {
                switch (codeRepresentation)
                {
                    case CodeRepresentationEnum.EdgeOneLine: return Process_EdgeOneLine(_baseEdge, _text, out rootEdge_new);

                    case CodeRepresentationEnum.EdgeAndManyLines: return Process_EdgeAndManyLines(_baseEdge, _text, out rootEdge_new);

                    case CodeRepresentationEnum.VertexAndManyLines: return Process_VertexAndManyLines(_baseEdge, _text);

                    case CodeRepresentationEnum.LinearizedManyLines: return Process_LinearizedManyLines(_baseEdge, _text, out rootEdge_new);

                    case CodeRepresentationEnum.ManyLinesExcludingParent: return Process_ManyLinesExcludingParent(_baseEdge, _text);
                }

                return null;
            }
            catch (Exception ex)
            {
                UserInteractionUtil.ShowException(
                    "Text2GraphProcessing.Process",
                    ex.GetType().ToString() + " : " + ex.Message + "\n" + ex.StackTrace,
                    ExceptionLevelEnum.Error);

                return null;
            }
        }

        public Text2GraphProcessing(IVertex formalTextLanguage)
        {
            FormalTextLanguage = formalTextLanguage;

            setupHelpVariables_onlyOnce();

            dict = DictionariesForFormalTextLanguageFactory.Get(formalTextLanguage);
        }
    }
}

