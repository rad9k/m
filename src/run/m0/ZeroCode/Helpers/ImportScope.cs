using m0.Foundation;
using m0.Graph;
using System;
using System.Collections.Generic;

namespace m0.ZeroCode.Helpers
{
    internal sealed class ImportScope
    {
        internal enum Kind
        {
            Named,
            NamedMeta,
            Direct,
            DirectMeta
        }

        internal enum Resolution
        {
            Missing,
            Found,
            Ambiguous
        }

        internal sealed class Binding
        {
            internal Kind ImportKind { get; }
            internal string Alias { get; }
            internal IVertex Target { get; set; }

            internal Binding(Kind kind, string alias, IVertex target)
            {
                ImportKind = kind;
                Alias = alias;
                Target = target;
            }
        }

        private static readonly string[] DeclarationMetas =
        {
            "$Import", "$ImportMeta", "$ImportDirect", "$ImportDirectMeta"
        };

        // Prefer the same formatting variants as the original meta-first import index.
        private static readonly Kind[] FormattingOrder =
        {
            Kind.NamedMeta, Kind.DirectMeta, Kind.Named, Kind.Direct
        };

        private readonly FormalTextLanguageDictinaries dictionaries;
        private SortedDictionary<int, List<Binding>>[] bindingsByKind;

        internal bool HasScopedImports => bindingsByKind != null;

        private string RootLinkPrefix => "$GraphRoot" + dictionaries.MetaSeparator + dictionaries.QuerySlash;

        internal string MakeRootLink(string query) => RootLinkPrefix + query;

        internal bool TryGetRootQuery(string link, out string query)
        {
            string prefix = RootLinkPrefix;
            if (link.StartsWith(prefix, StringComparison.Ordinal))
            {
                query = link.Substring(prefix.Length);
                return true;
            }

            query = null;
            return false;
        }

        private ImportScope(FormalTextLanguageDictinaries dictionaries)
        {
            this.dictionaries = dictionaries;
        }

        internal static ImportScope Capture(
            FormalTextLanguageDictinaries dictionaries,
            IVertex origin,
            bool includeOrigin,
            bool restrictToLanguageMetas = false)
        {
            var scope = new ImportScope(dictionaries);
            IReadOnlySet<IVertex> allowedMetas = restrictToLanguageMetas ? dictionaries.ImportAncestorMetas : null;
            foreach (var step in GraphUtil.WalkInEdgesBreadthFirst(origin, MinusZero.Instance.Root,
                followEdge: allowedMetas == null ? null : edge =>
                    (allowedMetas.Contains(edge.Meta) ||
                        ReferenceEquals(edge.Meta, MinusZero.Instance.Empty)) &&
                    !FormalTextLanguageDictinaries.IsDefaultImportListVertex(edge.From)))
            {
                if ((step.Distance == 0 && !includeOrigin) || scope.IsDefaultImportList(step.Vertex))
                    continue;

                scope.AddDeclarations(step.Vertex, step.Distance, restrictToLanguageMetas);
            }

            return scope;
        }

        private bool IsDefaultImportList(IVertex vertex)
        {
            return ReferenceEquals(vertex, dictionaries.importList)
                || ReferenceEquals(vertex, dictionaries.importMetaList)
                || ReferenceEquals(vertex, dictionaries.importDirectList)
                || ReferenceEquals(vertex, dictionaries.importDirectMetaList);
        }

        private void AddDeclarations(IVertex owner, int distance, bool directDeclarationsOnly)
        {
            for (int i = 0; i < DeclarationMetas.Length; i++)
            {
                Kind kind = (Kind)i;
                foreach (IEdge declaration in GraphUtil.GetQueryOut(owner, DeclarationMetas[i], null))
                {
                    if (directDeclarationsOnly && !ReferenceEquals(declaration.From, owner))
                        continue;

                    if (IsDirect(kind))
                    {
                        if (HasImportTarget(declaration.To))
                            Add(kind, null, declaration.To, distance);
                        continue;
                    }

                    IVertex name = declaration.To;
                    if (name?.Value == null)
                        continue;

                    foreach (IEdge link in GraphUtil.GetQueryOut(declaration.From, name, null))
                        if ((!directDeclarationsOnly || ReferenceEquals(link.From, owner)) &&
                            ReferenceEquals(link.Meta, name) && HasImportTarget(link.To))
                            Add(kind, name.Value.ToString(), link.To, distance);
                }
            }
        }

        internal Binding AddLocal(Kind kind, string alias, IVertex target)
        {
            return Add(kind, alias, target, 0);
        }

        private Binding Add(Kind kind, string alias, IVertex target, int distance)
        {
            bindingsByKind ??= new SortedDictionary<int, List<Binding>>[DeclarationMetas.Length];
            var distances = bindingsByKind[(int)kind] ??= new SortedDictionary<int, List<Binding>>();
            if (!distances.TryGetValue(distance, out List<Binding> bindings))
            {
                bindings = new List<Binding>();
                distances.Add(distance, bindings);
            }

            var binding = new Binding(kind, alias, target);
            bindings.Add(binding);
            return binding;
        }

        internal IEnumerable<Binding> GetCandidates()
        {
            foreach (Kind kind in FormattingOrder)
            {
                var distances = bindingsByKind?[(int)kind];
                if (distances != null)
                    foreach (var layer in distances.Values)
                        foreach (Binding binding in layer)
                            if (HasImportTarget(binding.Target))
                                yield return binding;
            }

            foreach (Kind kind in FormattingOrder)
                foreach (IEdge edge in GetDefaultList(kind).OutEdgesRaw)
                    if (HasImportTarget(edge.To))
                        yield return new Binding(kind, IsDirect(kind) ? null : edge.Meta?.Value?.ToString(), edge.To);
        }

        internal Resolution Resolve(string link, out IVertex target)
        {
            SplitNamedLink(link, out string alias, out string remainder);
            for (int i = 0; i < DeclarationMetas.Length; i++)
            {
                Kind kind = (Kind)i;
                if (!IsDirect(kind) && alias == null)
                    continue;

                Resolution resolution = ResolveKind(kind, alias, remainder, link, out target);
                if (resolution != Resolution.Missing)
                    return resolution;
            }

            target = null;
            return Resolution.Missing;
        }

        private Resolution ResolveKind(
            Kind kind,
            string alias,
            string remainder,
            string link,
            out IVertex target)
        {
            bool direct = IsDirect(kind);
            bool metaMode = !IsMeta(kind);
            var distances = bindingsByKind?[(int)kind];
            if (distances != null)
            {
                foreach (var layer in distances.Values)
                {
                    IVertex match = null;
                    foreach (Binding binding in layer)
                    {
                        if (!HasImportTarget(binding.Target) || (!direct && binding.Alias != alias))
                            continue;

                        // Named imports bind the alias itself. Direct imports only
                        // compete when the particular query matches.
                        IVertex candidate = direct ? binding.Target.Get(metaMode, link) : binding.Target;
                        if (!IsQueryResult(candidate))
                            continue;
                        if (match != null && !ReferenceEquals(match, candidate))
                        {
                            target = null;
                            return Resolution.Ambiguous;
                        }

                        match = candidate;
                    }

                    if (match != null)
                    {
                        target = direct ? match : match.Get(metaMode, remainder);
                        return IsQueryResult(target) ? Resolution.Found : Resolution.Missing;
                    }
                }
            }

            IVertex defaults = GetDefaultList(kind);
            target = direct
                ? defaults.Get(metaMode, dictionaries.QuerySlash + link)
                : GraphUtil.GetQueryOutFirst(defaults, alias, null)?.Get(metaMode, remainder);
            return IsQueryResult(target) ? Resolution.Found : Resolution.Missing;
        }

        private void SplitNamedLink(string link, out string alias, out string remainder)
        {
            alias = null;
            remainder = null;
            if (string.IsNullOrEmpty(link))
                return;

            int position = 0;
            if (link[0] == dictionaries.EscapedSequencePrefix)
            {
                alias = ZeroCodeCommon.tryEscapedLinkStringAndDeescape(dictionaries, link, ref position);
                if (alias == null)
                    return;
            }
            else
            {
                position = link.IndexOf(dictionaries.QuerySlash);
                if (position <= 0)
                    return;
                alias = link.Substring(0, position);
            }

            if (position >= link.Length - 1 || link[position] != dictionaries.QuerySlash)
            {
                alias = null;
                return;
            }

            remainder = link.Substring(position + 1);
        }

        private IVertex GetDefaultList(Kind kind)
        {
            switch (kind)
            {
                case Kind.Named: return dictionaries.importList;
                case Kind.NamedMeta: return dictionaries.importMetaList;
                case Kind.Direct: return dictionaries.importDirectList;
                default: return dictionaries.importDirectMetaList;
            }
        }

        internal static bool IsDirect(Kind kind) => kind == Kind.Direct || kind == Kind.DirectMeta;

        internal static bool IsMeta(Kind kind) => kind == Kind.NamedMeta || kind == Kind.DirectMeta;

        private static bool HasImportTarget(IVertex vertex) =>
            IsQueryResult(vertex) && vertex != MinusZero.Instance.Empty;

        // $Empty is a valid result of a graph query, but is also used as the
        // placeholder for an unresolved import declaration.
        private static bool IsQueryResult(IVertex vertex) =>
            vertex != null && !(vertex is ToVertexMock);
    }
}
