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
    internal sealed partial class Text2GraphSessionFast
    {
        IVertex r = m0.MinusZero.Instance.Root;

        ImportScope importScope;
        // Only valid during one pass. A peer can be loaded between two retries.
        private Dictionary<string, IVertex> peerLookups;
        private Dictionary<string, (ImportScope.Resolution Status, IVertex Target)> defaultLookups;

        class PendingImportResolution
        {
            public string Link;
            public ImportScope.Binding Binding;
        }

        class DeferredVertexLinkResolution
        {
            public Text2GraphSessionFast Owner;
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
                return r.Get(false, link) ?? TryLoadedPeer(link);

            IVertex target = ResolveLink(new ToVertexMock(link, parseRoot));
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

        // The directory vertex can still represent an earlier snapshot when a
        // previously missing peer is loaded directly. Consult registered stores
        // only after ordinary lookup failed; this must not initiate another load.
        private IVertex TryLoadedPeer(string link)
        {
            if (importScope.TryGetRootQuery(link, out string query))
                link = query;
            const string boundary = @"\$Store:";
            int split = link.IndexOf(boundary, StringComparison.Ordinal);
            if (split <= 0 || !FileSystemUtil.IsStartIdentifier(link))
                return null;
            string path = link[..split].Replace("'", "").Replace('\\', '/');
            if (MinusZero.Instance.GetStore(path) is not m0.Store.Text.TextStore peer ||
                peer.Root == null || ReferenceEquals(peer, baseVertex.Store))
                return null;
            string relative = link[(split + boundary.Length)..].TrimStart('\\');
            return relative.Length == 0 ? peer.Root : peer.Root.Get(false, relative);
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

            if (pendingResolutions.Count == 0)
                return 0;
            ResolvePendingImportsAfterParse();
            peerLookups = new(StringComparer.Ordinal);
            defaultLookups = new(StringComparer.Ordinal);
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

                if (!IsRetryableStoreLink(pending.Link) &&
                    HasUnresolvedParentType(pending.From))
                    continue;

                IVertex target = !pending.IsMeta && IsImportTargetEdge(placeholderEdge.From, placeholderEdge.Meta)
                    ? ResolveImportDeclarationTarget(pending.Link)
                    : null;
                if (IsUnresolvedDeferredVertex(target))
                    target = ResolveLink(new ToVertexMock(pending.Link, pending.From));

                if (IsUnresolvedDeferredVertex(target))
                    target = TryLoadedPeer(pending.Link);

                if (IsUnresolvedDeferredVertex(target))
                    continue;

                IEdge resolvedEdge;

                // Append then delete, same as ResolvePlaceholder: the deferred pass
                // must not change sibling visitation order relative to the original.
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

            peerLookups = null;
            defaultLookups = null;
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
        private bool published;

        private void ReleaseResolutionScratch()
        {
            lock (deferredVertexLinkResolutions)
            {
                if (!published)
                {
                    deferredVertexLinkResolutions.RemoveAll(item => ReferenceEquals(item.Owner, this));
                    return;
                }

                // Late retries only reorder parents whose edges are still pending.
                var retained = new Dictionary<IVertex, List<IEdge>>(ReferenceEqualityComparer.Instance);
                foreach (var item in deferredVertexLinkResolutions)
                    if (ReferenceEquals(item.Owner, this) &&
                        textualChildrenOrderByParent.TryGetValue(item.From, out var order))
                        retained.TryAdd(item.From, order);
                textualChildrenOrderByParent = retained;
            }
        }

        private void TransferRootLinks(IVertex source, IVertex destination, Dictionary<IEdge, IEdge> moved)
        {
            lock (deferredVertexLinkResolutions)
            {
                foreach (var pending in deferredVertexLinkResolutions)
                {
                    if (ReferenceEquals(pending.Owner, this) && ReferenceEquals(pending.From, source) &&
                        moved.TryGetValue(pending.PlaceholderEdge, out var edge))
                    {
                        pending.From = destination;
                        pending.PlaceholderEdge = edge;
                    }
                }
            }
            textualChildrenOrderByParent.Remove(source);
            textualChildrenOrderByParent[destination] = destination.OutEdgesRaw.ToList();
            published = true;
        }

        internal static void RetryAllDeferredVertexLinks()
        {
            List<Text2GraphSessionFast> owners;

            lock (deferredVertexLinkResolutions)
            {
                if (deferredVertexLinkRetryInProgress || deferredVertexLinkResolutions.Count == 0)
                    return;

                // Do not retry against a different store reopened under the same
                // name, or re-enter an owner still constructing its graph.
                var active = new HashSet<IStore>(MinusZero.Instance.Stores, ReferenceEqualityComparer.Instance);
                deferredVertexLinkResolutions.RemoveAll(p => p.Owner.published &&
                    (p.From.DisposedState != DisposeStateEnum.Live ||
                     (p.From.Store is m0.Store.Text.TextStore && !active.Contains(p.From.Store))));
                deferredVertexLinkRetryInProgress = true;

                owners =
                    deferredVertexLinkResolutions
                        .Select(
                            pending => pending.Owner)
                        .Where(
                            owner => owner.published)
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

                    foreach (Text2GraphSessionFast owner in owners)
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
                    foreach (Text2GraphSessionFast owner in owners)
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

        IVertex ResolveLink(ToVertexMock mock)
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
                    ResolveLink(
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

            // Store-qualified links are often repeated twice for each instance
            // (meta and $Is). Never cache parent-specific or relative lookups.
            if (peerLookups != null && IsStoreQualifiedLink(link) &&
                FileSystemUtil.IsStartIdentifier(link) &&
                !TryGetCurrentStoreRelativeImportLink(link, out _))
            {
                if (peerLookups.TryGetValue(link, out var peer)) return peer;
                return peerLookups[link] = ResolveNonLocalLink(link);
            }
            return ResolveNonLocalLink(link);
        }

        private IVertex ResolveNonLocalLink(string link)
        {
            ImportScope.Resolution resolution;
            IVertex importedVertex;
            // Scoped imports are stable for one ResolveGraphLinks / deferred pass.
            // Cache them too: OnlineRetail spends most of its time re-resolving the
            // same @System\... and @OnlineRetail\... links after each placeholder.
            if (defaultLookups != null && !IsStoreQualifiedLink(link))
            {
                if (!defaultLookups.TryGetValue(link, out var lookup))
                {
                    long started = Metrics?.Begin() ?? 0;
                    resolution = importScope.Resolve(link, out importedVertex);
                    defaultLookups.Add(link, (resolution, importedVertex));
                    if (Metrics != null)
                    {
                        Metrics.Imports++;
                        Metrics.Mark(ref started, ref Metrics.ImportTicks);
                    }
                }
                else
                {
                    (resolution, importedVertex) = lookup;
                    if (Metrics != null) Metrics.ImportCacheHits++;
                }
            }
            else
            {
                long started = Metrics?.Begin() ?? 0;
                resolution = importScope.Resolve(link, out importedVertex);
                if (Metrics != null)
                {
                    Metrics.Imports++;
                    Metrics.Mark(ref started, ref Metrics.ImportTicks);
                }
            }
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
            if (GraphUtil.GetValueAndCompareStrings(inEdge.Meta, link))
                return inEdge.Meta;

            IVertex found = GraphUtil.GetQueryOutFirst(inEdge.Meta, null, link);

            if (found != null)
                return found;

            IVertex edgeTargetVertex = GraphUtil.GetQueryOutFirst(inEdge.Meta, "$EdgeTarget", null);
            if (edgeTargetVertex != null)
            {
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

        IVertex CreateLink(string link, IVertex parent)
        {
            return new ToVertexMock(link, parent);
        }
        private bool ResolvePlaceholder(IEdge edge)
        {
            if (edge.Meta is ToVertexMock || edge.To is ToVertexMock)
            {
                long started = Metrics?.Begin() ?? 0;
                IVertex metaVertex = edge.Meta;

                IVertex toVertex = edge.To;

                string metaLink =
                    (metaVertex as ToVertexMock)?.mockData?.ToString();
                string toLink =
                    (toVertex as ToVertexMock)?.mockData?.ToString();

                if (metaVertex is ToVertexMock)
                    metaVertex = ResolveLink((ToVertexMock)metaVertex);

                if (toVertex is ToVertexMock targetMock)
                {
                    IVertex declaredTarget = IsImportTargetEdge(edge.From, metaVertex)
                        ? ResolveImportDeclarationTarget(toLink)
                        : null;
                    toVertex = IsUnresolvedImportTarget(declaredTarget)
                        ? ResolveLink(targetMock)
                        : declaredTarget;
                }

                if (Metrics != null)
                {
                    Metrics.Lookups++;
                    Metrics.Mark(ref started, ref Metrics.LookupTicks);
                }

                // Append the replacement, then delete the placeholder. The graph
                // walk reuses the same index so siblings stay ahead of the new
                // edge; RestoreOutgoingEdgesToTextualOrder puts it back cheaply.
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

        // Replacing a placeholder appends the new edge. Visit that edge after its
        // siblings, as a restart of the old depth-first traversal would do.
        private void ResolveGraphLinks()
        {
            peerLookups = new(StringComparer.Ordinal);
            defaultLookups = new(StringComparer.Ordinal);
            var seen = new HashSet<IVertex>(ReferenceEqualityComparer.Instance) { parseRoot };
            var pending = new Stack<(IVertex Parent, int Index)>();
            pending.Push((parseRoot, 0));
            while (pending.TryPop(out var frame))
            {
                var edges = frame.Parent.OutEdgesRaw;
                if (frame.Index >= edges.Count)
                    continue;
                IEdge edge = edges[frame.Index];
                if (ResolvePlaceholder(edge))
                {
                    pending.Push(frame);
                    continue;
                }
                pending.Push((frame.Parent, frame.Index + 1));
                if (edge.To != null && !VertexOperations.IsLink_OldVersion(edge) && seen.Add(edge.To))
                    pending.Push((edge.To, 0));
            }
            peerLookups = null;
            defaultLookups = null;
        }
    }
}
