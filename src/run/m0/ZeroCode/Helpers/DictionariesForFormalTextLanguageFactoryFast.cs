using m0.Foundation;
using m0.Graph;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace m0.ZeroCode.Helpers
{
    internal static class DictionariesForFormalTextLanguageFactoryFast
    {
        private static readonly ConditionalWeakTable<IVertex, FormalTextLanguageDictionariesFast> languages = new();

        internal static FormalTextLanguageDictionariesFast Get(IVertex language)
        {
            // Building default import lists registers incoming edges. Do it only once per language.
            lock (languages)
                return languages.GetValue(language, static key => new FormalTextLanguageDictionariesFast(key));
        }

        internal static void Evict(IVertex language)
        {
            lock (languages)
                languages.Remove(language);
        }
    }

    // Use the common punctuation and import contract without building the parser and UI indexes.
    internal sealed class FormalTextLanguageDictionariesFast : FormalTextLanguageDictinaries
    {
        internal readonly Dictionary<IVertex, List<IVertex>> ByMeta = new(ReferenceEqualityComparer.Instance);
        internal readonly Dictionary<IVertex, List<IVertex>> ByType = new(ReferenceEqualityComparer.Instance);
        internal readonly HashSet<IVertex> EmptyKeywords = new(ReferenceEqualityComparer.Instance);
        internal readonly Dictionary<IVertex, IEdge> FirstEdges = new(ReferenceEqualityComparer.Instance);

        private static readonly Regex separators = new(@"\(\?<[^>]*>\)|\(\*|\*\)|\(\+|\+\)");

        internal FormalTextLanguageDictionariesFast(IVertex language) : base(language)
        {
            IVertex defaults = GraphUtil.GetQueryOutFirst(language, "DefaultImports", null);
            if (defaults != null)
            {
                AddImports(defaults, "$Import", importList, false);
                AddImports(defaults, "$ImportMeta", importMetaList, false);
                AddImports(defaults, "$ImportDirect", importDirectList, true);
                AddImports(defaults, "$ImportDirectMeta", importDirectMetaList, true);
            }

            allKeywordsSubstringsDictionary = new Dictionary<char, List<string>>();
            allKeywordsSubstringsDictionary_onlyFirstPart = new Dictionary<char, List<string>>();
            IVertex keywords = GraphUtil.GetQueryOutFirst(language, "Keywords", null);
            foreach (IEdge declaration in GraphUtil.GetQueryOut(keywords, "$Keyword", null))
            {
                IVertex definition = declaration.To;
                if (GraphUtil.ExistQueryOut(definition, "$$NewVertexKeyword", null))
                    continue;
                if (GraphUtil.ExistQueryOut(definition, "$$EmptyKeyword", null))
                    EmptyKeywords.Add(definition);
                else if (!GraphUtil.ExistQueryOut(definition, "$$LinkKeyword", null))
                    IndexLiterals(definition.Value.ToString());

                IEdge first = FirstStructuralEdge(definition);
                FirstEdges[definition] = first;
                if (first?.Meta == null)
                    continue;
                bool any = GraphUtil.GetValueAndCompareStrings(first.Meta, "(?<ANY>)");
                IVertex key = any ? GraphUtil.GetQueryOutFirst(first.To, "$Is", null) : first.Meta;
                if (key == null)
                    continue;
                var index = any ? ByType : ByMeta;
                if (!index.TryGetValue(key, out var candidates))
                    index.Add(key, candidates = new List<IVertex>());
                candidates.Add(definition);
            }
            AddLiteral(allKeywordsSubstringsDictionary, " ");
        }

        internal static IEdge FirstStructuralEdge(IVertex definition)
        {
            foreach (IEdge edge in definition)
                if (!ZeroCodeUtil.IsDoubleDolarMeta(edge))
                    return edge;
            return null;
        }

        private static void AddImports(IVertex defaults, string kind, IVertex list, bool direct)
        {
            foreach (IEdge edge in GraphUtil.GetQueryOut(defaults, kind, null))
            {
                IVertex target = direct ? edge.To : GraphUtil.GetQueryOutFirst(defaults, edge.To, null);
                if (target != null)
                    list.AddEdge(direct ? edge.Meta : edge.To, target);
            }
        }

        private void IndexLiterals(string template)
        {
            string[] parts = separators.Split(template);
            for (int i = 0; i < parts.Length; i++)
            {
                string literal = parts[i].Trim();
                if (literal.Length == 0 || literal[0] == CodeGraphLinkPrefix)
                    continue;
                AddLiteral(allKeywordsSubstringsDictionary, literal);
                if (i == 0)
                    AddLiteral(allKeywordsSubstringsDictionary_onlyFirstPart, literal);
            }
        }

        private static void AddLiteral(IDictionary<char, List<string>> index, string literal)
        {
            if (!index.TryGetValue(literal[0], out var literals))
                index.Add(literal[0], literals = new List<string>());
            if (!literals.Contains(literal))
                literals.Add(literal);
        }
    }
}
