using m0.Graph;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using static m0.ZeroCode.Text2GraphGrammarCompiler;

namespace m0.ZeroCode
{
    internal sealed partial class Text2GraphSessionFast
    {
        internal CompiledRecognizer Compiled;

        // A cursor is copied at a branch. Captures form a persistent chain so a
        // failing alternative cannot change a sibling or a memoized child.
        internal struct MatchCursor
        {
            internal int Position, Line, Count;
            internal Capture Arguments;
            internal TextRange Body;
        }

        internal sealed record Capture(string Name, CompiledMatch Value, Capture Previous);
        internal sealed record CompiledMatch(Rule Rule, MatchCursor Cursor, string Value, CompiledMatch Local)
        {
            internal int End => Local?.End ?? Cursor.Position;
            internal int LastLine => Local?.LastLine ?? Cursor.Line;
        }

        internal readonly record struct Context(int Start, int Line, int Group, int Depth, int Limit,
            bool HasSuffix, bool Stop, bool Top, bool Local, bool MultilineParent, bool Space);

        internal sealed class CompiledRecognizer
        {
            internal readonly Text2GraphSessionFast Session;
            internal readonly Text2GraphGrammarCompiler Grammar;
            internal int Invocations, LastLine;
            private readonly Dictionary<Context, CompiledMatch> cache = new();
            private readonly List<CompiledFrame> frames = new();
            private int depth;
            private int maskLine = -1;
            private long lineMask;

            internal CompiledRecognizer(Text2GraphSessionFast session, Text2GraphGrammarCompiler grammar)
            {
                Session = session;
                Grammar = grammar;
            }

            internal List<Candidate> Recognize(ParsingStack stack)
            {
                cache.Clear();
                LastLine = stack.endLine;
                var result = Match(new Context(stack.currentLineInfo.lineBeg, stack.lineNo, 0, 0,
                    Session.text.Length - 1, false, false, true, false, false, false));
                if (result == null) return null;
                stack.GoToLine(result.LastLine);
                return new List<Candidate>(1) { Materialize(result, stack) };
            }

            internal long Mask(int number)
            {
                if (maskLine == number) return lineMask;
                var line = Session.lineInfoList[number];
                if (line.EndOfBlock != -1 || (line.SameIndent >= 0 &&
                    Session.lineInfoList[line.SameIndent].startsWithLineContinuation)) return -1;
                long bits = 0;
                for (int i = line.lineBeg; i <= line.lineEnd; i++) bits |= 1L << Session.text[i];
                maskLine = number;
                return lineMask = bits;
            }

            internal CompiledMatch Match(Context key)
            {
                if (key.Start >= Session.text.Length - 1 || key.Start == key.Limit ||
                    key.Start > Session.lineInfoList[key.Line].lineEnd) return null;
                if (cache.TryGetValue(key, out var hit))
                {
                    if (Session.Metrics != null) Session.Metrics.MemoHits++;
                    return hit;
                }
                // A cycle at the identical position and context cannot consume input.
                cache.Add(key, null);
                if (depth >= 64 && !RuntimeHelpers.TryEnsureSufficientExecutionStack())
                    return null;
                if (depth == frames.Count) frames.Add(new CompiledFrame(this));
                var frame = frames[depth++];
                var result = frame.Resolve(key);
                depth--;
                cache[key] = result;
                return result;
            }

            private Candidate Materialize(CompiledMatch match, ParsingStack stack)
            {
                var cursor = match.Cursor;
                var result = new Candidate(match.Rule.Pattern, Session)
                {
                    matchedOnPositionInText = cursor.Position,
                    multiParameterCount = cursor.Count
                };
                if (match.Value != null)
                {
                    object value = match.Value;
                    if (Session.dict.linkKeywordByGroupsDictionary.TryGetValue("", out var links) &&
                        links.Contains(match.Rule.Pattern.Vertex))
                        value = new ToVertexMock(ZeroCodeCommon.stringFromLinkKeywordString(Session.dict, match.Value), null);
                    result.AddParameter("value", value);
                }
                for (var arg = cursor.Arguments; arg != null; arg = arg.Previous)
                {
                    object child = arg.Value.Rule == null
                        ? new ToVertexMock(arg.Value.Value, null) : Materialize(arg.Value, stack);
                    result.AddParameter(arg.Name, child);
                }
                if (cursor.Count > 1)
                    foreach (var list in result.parameters.Values) list.Reverse();
                if (cursor.Body != null) stack.subTextRanges[result] = cursor.Body;
                if (match.Local != null) result.LocalRootNext = Materialize(match.Local, stack);
                return result;
            }
        }

        internal sealed partial class CompiledFrame
        {
            private readonly CompiledRecognizer owner;
            private readonly Text2GraphSessionFast session;
            private readonly Text2GraphGrammarCompiler grammar;
            private readonly string text;
            private Context context;
            private CompiledMatch best;
            private Rule current;
            private int parentTabs;
            private long mask;

            internal CompiledFrame(CompiledRecognizer owner)
            {
                this.owner = owner;
                session = owner.Session;
                grammar = owner.Grammar;
                text = session.text;
            }

            internal CompiledMatch Resolve(Context key)
            {
                context = key;
                best = null;
                current = null;
                parentTabs = session.lineInfoList[key.Line].tabCount;
                var group = grammar.Groups[key.Group];
                var cursor = new MatchCursor { Position = key.Start, Line = key.Line };
                var atom = ScanAtom(group, cursor, out bool stop);
                if (stop) return atom;
                if (group.Name == "Atom" || key.Depth > (key.Group == 0 ? 1 : 2)) return null;

                var matcher = key.Local ? group.Local : group.Normal;
                if (matcher != null)
                {
                    mask = key.MultilineParent ? -1 : owner.Mask(key.Line);
                    owner.Invocations++;
                    matcher(this, cursor);
                }
                return best ?? atom;
            }

            public void TryRule(int id, MatchCursor cursor)
            {
                current = grammar.Rules[id];
                if (session.Metrics != null) session.Metrics.Attempts++;
                grammar.Bodies[id](this, cursor);
            }

            public void Accept(MatchCursor cursor)
            {
                if (cursor.Position <= context.Start ||
                    (best != null && best.Cursor.Position > cursor.Position)) return;
                var local = Continuation(current, cursor);
                if (best != null && best.Cursor.Position == cursor.Position)
                {
                    int end = local?.End ?? cursor.Position;
                    if (best.End > end || (best.End == end && best.Rule.Order <= current.Order)) return;
                }
                best = new CompiledMatch(current, cursor, null, local);
            }

            private CompiledMatch Continuation(Rule rule, MatchCursor cursor)
            {
                if (rule.LocalGroup < 0) return null;
                int pos = cursor.Position;
                if (!context.Space)
                    while (pos < text.Length && text[pos] == ' ') pos++;
                if (pos <= context.Start || pos > session.lineInfoList[cursor.Line].lineEnd) return null;
                return owner.Match(new Context(pos, cursor.Line, rule.LocalGroup, 0, text.Length - 1,
                    false, false, true, true, false, context.Space));
            }

            private CompiledMatch ScanAtom(Group group, MatchCursor cursor, out bool stop)
            {
                stop = false;
                int start = cursor.Position, pos = start;
                var dict = session.dict;
                var line = session.lineInfoList[cursor.Line];
                bool link = ZeroCodeCommon.isLinkString(dict, text, start);
                if (!link && ZeroCodeCommon.testIfIsKeywordSubstring(start, text, dict.allKeywordsSubstringsDictionary, null))
                    return null;
                if (!context.Top && link)
                {
                    string path = ZeroCodeCommon.tryStringFromLinkString(dict, text, start, ref pos, context.Limit,
                        dict.allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts);
                    cursor.Position = pos;
                    stop = true;
                    return path == null ? null : new CompiledMatch(null, cursor, path, null);
                }
                Rule[] alternatives;
                string value = null;
                if (text[start] == dict.NewVertexPrefix)
                {
                    pos = session.LiteralEnd(text, start, line.lineEnd + 1);
                    if (pos < 0)
                    {
                        line.InvalidLiteral = stop = true;
                        return null;
                    }
                    alternatives = group.Quoted;
                    if (alternatives.Length > 0)
                        value = ZeroCodeCommon.stringFromNewVertexString(dict, text[start..pos]);
                }
                else
                {
                    value = ZeroCodeCommon.tryEscapedLinkStringAndDeescape(dict, text, ref pos);
                    alternatives = group.Bare;
                    if (value == null)
                    {
                        if (pos != start)
                        {
                            line.InvalidLiteral = stop = true;
                            return null;
                        }
                        bool path = ZeroCodeCommon.isLinkKeywordString(dict, text, pos);
                        if (path) alternatives = group.Links;
                        bool escaped = false;
                        while (++pos <= line.lineEnd && pos != context.Limit)
                        {
                            if (path)
                            {
                                if (!escaped && text[pos] == dict.EscapedSequencePrefix) escaped = true;
                                else if (escaped && text[pos] == dict.EscapedSequenceSuffix) escaped = false;
                                if (!escaped && ZeroCodeCommon.testIfIsKeywordSubstring(pos, text,
                                    dict.allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts,
                                    dict.allKeywordsSubstringsNegativeDictionary_witchoutLinkKeywordParts)) break;
                            }
                            else if (ZeroCodeCommon.testIfIsKeywordSubstring(pos, text,
                                dict.allKeywordsSubstringsDictionary_witchoutAlpha, null)) break;
                        }
                    }
                }
                stop = context.Group != 0 && (context.HasSuffix
                    ? pos == context.Limit && context.Depth > 2
                    : pos + 1 == context.Limit || context.Depth > 0);
                if (alternatives.Length == 0) return null;
                cursor.Position = pos;
                if (!stop) FollowBody(ref cursor, false);
                CompiledMatch result = null;
                foreach (var rule in alternatives)
                {
                    var local = Continuation(rule, cursor);
                    if (result == null || (local?.End ?? cursor.Position) > result.End)
                        result = new CompiledMatch(rule, cursor, value ??= text[start..pos], local);
                }
                return result;
            }
        }
    }
}
