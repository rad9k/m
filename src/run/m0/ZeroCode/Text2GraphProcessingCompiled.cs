using m0.Foundation;
using m0.ZeroCode.Helpers;
using m0.ZeroTypes;
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace m0.ZeroCode
{
    public sealed class Text2GraphProcessingCompiled
    {
        private static readonly ConditionalWeakTable<IVertex, Binding> languages = new();
        private readonly IVertex language;
        internal int LastRuleInvocations { get; private set; }

        private sealed class Binding
        {
            internal readonly Text2GraphGrammarCompiler Grammar;
            internal int Active;
            internal bool Retired;

            internal Binding(IVertex language)
            {
                if (!RuntimeFeature.IsDynamicCodeSupported || !RuntimeFeature.IsDynamicCodeCompiled)
                    throw new PlatformNotSupportedException("The compiled ZeroCode parser requires dynamic IL and JIT support.");
                long start = Stopwatch.GetTimestamp();
                // Share Fast's Get() index so default-import list mutations (and the
                // rest of the platform) stay visible to TextStore loads.
                var index = DictionariesForText2GraphProcessingFast.Get(language);
                double indexMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                Grammar = new Text2GraphGrammarCompiler(index, indexMs);
            }

            internal static void Release(DictionariesForText2GraphProcessingFast index)
            {
                // FormalTextLanguageDictinaries pins four private import lists.
                index.importList.RemoveExternalReference();
                index.importMetaList.RemoveExternalReference();
                index.importDirectList.RemoveExternalReference();
                index.importDirectMetaList.RemoveExternalReference();
            }
        }

        public Text2GraphProcessingCompiled(IVertex formalTextLanguage) =>
            language = formalTextLanguage ?? throw new ArgumentNullException(nameof(formalTextLanguage));

        // Call after editing any part of the language in place. Existing parser
        // instances acquire the new version at their next Process entry.
        public static void Invalidate(IVertex language)
        {
            lock (languages)
            {
                Binding binding = null;
                if (languages.TryGetValue(language, out binding))
                {
                    languages.Remove(language);
                    binding.Retired = true;
                }

                DictionariesForText2GraphProcessingFast.Evict(language);

                if (binding != null && binding.Active == 0)
                    Binding.Release(binding.Grammar.Index);
            }
        }

        private Binding GetBinding() => languages.GetValue(language, static key => new Binding(key));

        internal Text2GraphGrammarCompiler Prepare()
        {
            lock (languages) return GetBinding().Grammar;
        }

        public IVertex Process(IEdge baseEdge, string text, CodeRepresentationEnum mode, out IEdge rootEdge_new) =>
            Process(baseEdge, text, mode, out rootEdge_new, null);

        internal IVertex Process(IEdge baseEdge, string text, CodeRepresentationEnum mode,
            out IEdge rootEdge_new, Text2GraphParserMetrics metrics)
        {
            Binding binding;
            lock (languages)
            {
                binding = GetBinding();
                binding.Active++;
            }
            var session = new Text2GraphSessionFast(binding.Grammar.Index) { Metrics = metrics };
            try
            {
                session.Compiled = new Text2GraphSessionFast.CompiledRecognizer(session, binding.Grammar);
                return session.Process(baseEdge, text, mode, out rootEdge_new);
            }
            finally
            {
                LastRuleInvocations = session.Compiled?.Invocations ?? 0;
                // Deferred links can keep the session alive long after parsing.
                session.Compiled = null;
                lock (languages)
                {
                    if (--binding.Active == 0 && binding.Retired) Binding.Release(binding.Grammar.Index);
                }
            }
        }
    }
}
