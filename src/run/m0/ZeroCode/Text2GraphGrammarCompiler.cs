using m0.Foundation;
using m0.ZeroCode.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using static m0.ZeroCode.Text2GraphSessionFast;

namespace m0.ZeroCode
{
    // The grammar is immutable once published. Only numeric operands and literal
    // characters go into IL; graph objects are held by the per-language binding.
    internal sealed class Text2GraphGrammarCompiler
    {
        internal delegate void Matcher(CompiledFrame frame, MatchCursor cursor);
        internal sealed record Rule(Pattern Pattern, int Order, bool Multiline, bool Stop, int LocalGroup);
        internal sealed record Parameter(string Name, int Group, string Suffix, string Closing, bool Repeated);
        internal sealed class Group
        {
            internal readonly string Name;
            internal readonly Rule[] Bare, Quoted, Links;
            internal Matcher Normal, Local;

            internal Group(string name, Rule[] bare, Rule[] quoted, Rule[] links)
            {
                Name = name;
                Bare = bare;
                Quoted = quoted;
                Links = links;
            }
        }

        internal sealed class Prefix
        {
            internal readonly Dictionary<char, Prefix> Children = new();
            internal readonly List<int> Rules = new();
        }

        internal readonly DictionariesForText2GraphProcessingFast Index;
        internal readonly Rule[] Rules;
        internal readonly Group[] Groups;
        internal readonly Matcher[] Bodies;
        internal readonly List<Parameter> Parameters = new();
        private readonly Dictionary<string, int> names = new(StringComparer.Ordinal);
        private readonly Dictionary<Pattern, int> ids = new();
        private readonly int[] prefixLengths;

        internal readonly double IndexMilliseconds, EmitMilliseconds;

        internal Text2GraphGrammarCompiler(DictionariesForText2GraphProcessingFast index, double indexMilliseconds)
        {
            IndexMilliseconds = indexMilliseconds;
            Index = index;
            void Register(string name) => names.TryAdd(name ?? "", names.Count);
            Register("");
            foreach (var key in index.IndexedGroups) Register(key.Group);
            foreach (var pattern in index.Patterns.Values)
            {
                ids.Add(pattern, ids.Count);
                Register(index.Info[pattern.Vertex].LocalRootKeywordsGroup);
                foreach (var parameter in pattern.Parameters.Values) Register(parameter.Filter);
            }
            Rules = new Rule[ids.Count];
            prefixLengths = new int[ids.Count];
            foreach (var (pattern, id) in ids)
            {
                var info = index.Info[pattern.Vertex];
                Rules[id] = new Rule(pattern, id, info.hasCRLF, info.NonSelfRecursiveParameters,
                    info.HasLocalRoot ? names[info.LocalRootKeywordsGroup ?? ""] : -1);
                int end = 0;
                while (end < pattern.Text.Length && !pattern.Parameters.ContainsKey(end) &&
                       !pattern.Repetitions.ContainsKey(end) && !BeforeSub(pattern, end) &&
                       pattern.Text[end] != '\r') end++;
                prefixLengths[id] = end;
            }
            Groups = new Group[names.Count];
            foreach (var (name, number) in names)
            {
                Rule[] Special(IDictionary<string, IList<IVertex>> source) =>
                    source.TryGetValue(name, out var list)
                        ? list.Select(v => Rules[ids[index.Patterns[v]]]).ToArray() : Array.Empty<Rule>();
                Groups[number] = new Group(name, Special(index.emptyKeywordByGroups),
                    Special(index.newVertexKeywordByGroups), Special(index.linkKeywordByGroupsDictionary));
            }
            Bodies = new Matcher[Rules.Length];
            long emissionStart = Stopwatch.GetTimestamp();
            foreach (var key in index.IndexedGroups)
            {
                var root = new Prefix();
                // The space bucket contains every definition in declaration order.
                foreach (var pattern in index.Candidates(key.Group, key.Local, ' '))
                {
                    int id = ids[pattern];
                    var node = root;
                    for (int i = 0; i < prefixLengths[id]; i++)
                    {
                        char c = pattern.Text[i];
                        if (!node.Children.TryGetValue(c, out var next))
                            node.Children.Add(c, next = new Prefix());
                        node = next;
                    }
                    node.Rules.Add(id);
                    Bodies[id] ??= Text2GraphIlEmitter.EmitRule(this, Rules[id], prefixLengths[id]);
                }
                var group = Groups[names[key.Group]];
                var dispatch = Text2GraphIlEmitter.EmitGroup(root, Rules);
                if (key.Local) group.Local = dispatch;
                else group.Normal = dispatch;
            }
            EmitMilliseconds = Stopwatch.GetElapsedTime(emissionStart).TotalMilliseconds;
        }

        internal static bool BeforeSub(Pattern pattern, int at) =>
            at < pattern.Text.Length && pattern.Text.AsSpan(at + 1).StartsWith("(?<SUB>)");

        internal int Bind(Pattern.Parameter parameter, Pattern.Repetition repeat)
        {
            string suffix = parameter.Suffix, closing = "";
            if (repeat != null)
            {
                string tail = repeat.Body[(parameter.End - repeat.Start)..^repeat.Separator.Length];
                suffix = tail + repeat.Separator;
                closing = tail + repeat.Closing;
            }
            Parameters.Add(new Parameter(parameter.Name, names[parameter.Filter], suffix, closing, repeat != null));
            return Parameters.Count - 1;
        }
    }
}
