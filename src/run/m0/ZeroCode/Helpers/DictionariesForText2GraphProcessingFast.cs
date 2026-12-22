using m0.Foundation;
using m0.Graph;
using m0.ZeroTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using static m0.ZeroCode.Text2GraphSessionFast;

namespace m0.ZeroCode.Helpers
{
    internal sealed class DictionariesForText2GraphProcessingFast : FormalTextLanguageDictinaries
    {
        private static readonly ConditionalWeakTable<IVertex, DictionariesForText2GraphProcessingFast> languages = new();
        private static readonly Regex separators = new(@"\(\?<[^>]*>\)|\(\*|\*\)|\(\+|\+\)");
        internal readonly Dictionary<IVertex, KeywordInfo> Info = new(ReferenceEqualityComparer.Instance);
        internal readonly Dictionary<IVertex, Pattern> Patterns = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<(string Group, bool Local), PrefixIndex> groups = new();
        private readonly HashSet<IVertex> instructions = new(ReferenceEqualityComparer.Instance);
        internal readonly record struct Emission(IEdge Edge, bool Link, bool LocalRoot, bool Repeated,
            bool RepeatedChild, string Parameter);
        internal readonly Dictionary<IVertex, Emission[]> Templates = new(ReferenceEqualityComparer.Instance);

        internal static DictionariesForText2GraphProcessingFast Get(IVertex language)
        {
            // The import lists attach incoming edges. Never build two competing copies.
            lock (languages)
                return languages.GetValue(language, static key => new DictionariesForText2GraphProcessingFast(key));
        }

        // Drop the shared index so the next Get rebuilds keyword tables and default
        // imports from the live language vertex. Compiled.Invalidate uses this.
        internal static void Evict(IVertex language)
        {
            lock (languages)
                languages.Remove(language);
        }

        internal static DictionariesForText2GraphProcessingFast BuildForCompilation(IVertex language)
        {
            lock (languages)
                return new DictionariesForText2GraphProcessingFast(language);
        }

        internal IEnumerable<(string Group, bool Local)> IndexedGroups => groups.Keys;

        private sealed class PrefixIndex
        {
            private readonly Dictionary<char, Pattern[]> starts = new();
            private readonly Pattern[] fallback;
            private readonly Pattern[] all;

            internal PrefixIndex(List<Pattern> patterns)
            {
                all = patterns.ToArray();
                // Parameter-first and optional patterns must keep their declaration
                // order relative to literal patterns, including at ambiguous prefixes.
                static bool Variable(Pattern p) => p.Text.Length == 0 ||
                    p.Text.StartsWith("(?<", StringComparison.Ordinal) ||
                    p.Text.StartsWith("(*", StringComparison.Ordinal);
                fallback = all.Where(Variable).ToArray();
                foreach (char c in all.Where(p => !Variable(p)).Select(p => p.Text[0]).Distinct())
                    starts[c] = all.Where(p => Variable(p) || p.Text[0] == c).ToArray();
            }

            internal Pattern[] For(char c) => c == ' ' ? all : starts.GetValueOrDefault(c, fallback);
        }

        internal Pattern[] Candidates(string group, bool local, char first) =>
            groups.TryGetValue((group, local), out var index) ? index.For(first) : Array.Empty<Pattern>();

        internal bool IsInstruction(IVertex pattern) => instructions.Contains(pattern);

        private DictionariesForText2GraphProcessingFast(IVertex language) : base(language)
        {
            var defaults = GraphUtil.GetQueryOutFirst(language, "DefaultImports", null);
            if (defaults != null)
            {
                AddImports(defaults, "$Import", importList, false);
                AddImports(defaults, "$ImportMeta", importMetaList, false);
                AddImports(defaults, "$ImportDirect", importDirectList, true);
                AddImports(defaults, "$ImportDirectMeta", importDirectMetaList, true);
            }
            emptyKeywordByGroups = ZeroCodeUtil.GetFilteredKeywordListByGroup(language, "$$EmptyKeyword");
            newVertexKeywordByGroups = ZeroCodeUtil.GetFilteredKeywordListByGroup(language, "$$NewVertexKeyword");
            linkKeywordByGroupsDictionary = ZeroCodeUtil.GetFilteredKeywordListByGroup(language, "$$LinkKeyword");
            allKeywordsSubstringsDictionary = new Dictionary<char, List<string>>();
            allKeywordsSubstringsDictionary_onlyFirstPart = new Dictionary<char, List<string>>();
            allKeywordsSubstringsDictionary_witchoutAlpha = new Dictionary<char, List<string>>();
            allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts = new Dictionary<char, List<string>>();
            allKeywordsSubstringsNegativeDictionary_witchoutLinkKeywordParts = new();
            foreach (string part in CodeViewTimeLinkKeywordParts)
                AddLiteral(allKeywordsSubstringsNegativeDictionary_witchoutLinkKeywordParts, part);
            IndexLiterals(" ", false);

            var grouped = new Dictionary<(string Group, bool Local), List<Pattern>>();
            var keywords = GraphUtil.GetQueryOutFirst(language, "Keywords", null);
            foreach (IEdge edge in GraphUtil.GetQueryOut(keywords, "$Keyword", null))
            {
                var definition = edge.To;
                var pattern = new Pattern(definition);
                Patterns.Add(definition, pattern);
                IVertex local = GraphUtil.DeepFindOneByMeta(definition, "$$LocalRoot", false);
                Info.Add(definition, new KeywordInfo
                {
                    HasLocalRoot = local != null,
                    LocalRootKeywordsGroup = GraphUtil.GetStringValueOrNull(local),
                    NonSelfRecursiveParameters = GraphUtil.ExistQueryOut(definition, "$$NonSelfRecursiveParameters", null),
                    hasCRLF = pattern.Text.Contains("\r\n")
                });
                if (GraphUtil.ExistQueryOut(definition, "$$EmptyKeyword", null) ||
                    GraphUtil.ExistQueryOut(definition, "$$NewVertexKeyword", null) ||
                    GraphUtil.ExistQueryOut(definition, "$$LinkKeyword", null))
                    continue;

                bool canStartLocal = definition.OutEdges.Any(e => GraphUtil.ExistQueryOut(e.To, "$$StartInLocalRoot", null));
                void Register(string group, bool localOnly)
                {
                    var key = (group, localOnly);
                    if (!grouped.TryGetValue(key, out var list))
                        grouped.Add(key, list = new());
                    list.Add(pattern);
                }
                void AddGroup(string group)
                {
                    Register(group, false);
                    if (canStartLocal) Register(group, true);
                }
                AddGroup("");
                foreach (IEdge group in GraphUtil.GetQueryOut(definition, "$$KeywordGroup", null))
                    AddGroup(GraphUtil.GetStringValueOrNull(group.To));
                string[] pieces = separators.Split((string)definition.Value);
                for (int i = 0; i < pieces.Length; i++)
                    IndexLiterals(pieces[i].Trim(), i == 0);
            }
            foreach (var pair in grouped)
                groups.Add(pair.Key, new PrefixIndex(pair.Value));
            if (NextAtomMeta != null)
                IndexInstructions();
            CompileTemplates();
        }

        private void IndexInstructions()
        {
            var system = GraphUtil.GetQueryOutFirst(MinusZero.Instance.Root, null, "System");
            var meta = GraphUtil.GetQueryOutFirst(system, null, "Meta");
            var uml = GraphUtil.GetQueryOutFirst(meta, null, "ZeroUML");
            instructions_HasNextEdge = new(ReferenceEqualityComparer.Instance);
            void Register(IVertex type)
            {
                if (GraphUtil.ExistQueryOut(type, null, "Next"))
                    instructions_HasNextEdge.Add(type);
            }
            foreach (var group in uml.OutEdges)
            {
                Register(group.To);
                foreach (var type in group.To.OutEdges)
                    Register(type.To);
            }
        }

        private void CompileTemplates()
        {
            var pending = new Stack<IVertex>(Patterns.Keys);
            while (pending.TryPop(out var vertex))
            {
                if (Templates.ContainsKey(vertex)) continue;
                if (NextAtomMeta != null && InstructionHelpers.GetAllIs(vertex).Any(e => instructions_HasNextEdge.Contains(e.To)))
                    instructions.Add(vertex);
                var members = new List<Emission>();
                foreach (var edge in vertex.OutEdges)
                {
                    if (ZeroCodeUtil.IsDoubleDolarMeta(edge)) continue;
                    bool link = VertexOperations.IsLink_OldVersion(edge);
                    var target = edge.To;
                    var value = GraphUtil.GetStringValueOrNull(target);
                    string parameter = value != null && value.StartsWith("(?<", StringComparison.Ordinal) &&
                        value.EndsWith(">)", StringComparison.Ordinal) ? value[3..^2] : null;
                    members.Add(new Emission(edge, link, GraphUtil.ExistQueryOut(target, "$$LocalRoot", null),
                        GraphUtil.ExistQueryOut(target, "$$KeywordManyRoot", null),
                        target.InEdgesRaw.Any(e => GraphUtil.ExistQueryOut(e.From, "$$KeywordManyRoot", null)), parameter));
                    if (!link) pending.Push(target);
                }
                Templates.Add(vertex, members.ToArray());
            }
        }

        private static void AddImports(IVertex defaults, string kind, IVertex list, bool direct)
        {
            foreach (var edge in GraphUtil.GetQueryOut(defaults, kind, null))
            {
                var target = direct ? edge.To : GraphUtil.GetQueryOutFirst(defaults, edge.To, null);
                if (target != null) list.AddEdge(direct ? edge.Meta : edge.To, target);
            }
        }

        private void IndexLiterals(string literal, bool first)
        {
            if (literal.Length == 0 || literal[0] == CodeGraphLinkPrefix) return;
            AddLiteral(allKeywordsSubstringsDictionary, literal);
            if (first) AddLiteral(allKeywordsSubstringsDictionary_onlyFirstPart, literal);
            if (char.IsLetter(literal[0])) return;
            AddLiteral(allKeywordsSubstringsDictionary_witchoutAlpha, literal);
            if (!CodeViewTimeLinkKeywordParts.Contains(literal))
                AddLiteral(allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts, literal);
        }

        private static void AddLiteral(IDictionary<char, List<string>> index, string literal)
        {
            if (!index.TryGetValue(literal[0], out var list))
                index.Add(literal[0], list = new());
            if (!list.Contains(literal)) list.Add(literal);
        }
    }
}
