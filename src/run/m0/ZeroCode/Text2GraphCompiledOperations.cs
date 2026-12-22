using System;
using System.Runtime.CompilerServices;

namespace m0.ZeroCode
{
    internal sealed partial class Text2GraphSessionFast
    {
        // Fixed call targets of the IL emitter. Positions are exclusive ends,
        // including for links (the interpreted matcher has two conventions).
        internal sealed partial class CompiledFrame
        {
            public bool MayContain(long required) => (mask & required) == required;

            public bool PrefixLiteral(ref MatchCursor cursor, string literal)
            {
                current = null;
                int end = cursor.Position + literal.Length;
                if (end <= session.lineInfoList[cursor.Line].lineEnd + 1 &&
                    (!context.Stop || end <= context.Limit) &&
                    text.AsSpan(cursor.Position, literal.Length).SequenceEqual(literal))
                {
                    cursor.Position = end;
                    FollowBody(ref cursor, false);
                    return true;
                }
                foreach (char expected in literal)
                {
                    if (Peek(ref cursor, expected) != expected) return false;
                    Advance(ref cursor, false);
                }
                return true;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int Peek(ref MatchCursor cursor, int expected)
            {
                int pos = cursor.Position;
                if (expected != ' ')
                    while (pos < text.Length && text[pos] == ' ') pos++;
                if (pos >= text.Length || (context.Stop && pos >= context.Limit)) return -1;
                cursor.Position = pos;
                return text[pos];
            }

            public void Advance(ref MatchCursor cursor, bool sub)
            {
                cursor.Position++;
                if (sub || context.MultilineParent || cursor.Position == session.lineInfoList[cursor.Line].lineEnd + 1)
                    FollowBody(ref cursor, sub);
            }

            private void FollowBody(ref MatchCursor cursor, bool sub)
            {
                var line = session.lineInfoList[cursor.Line];
                if (!line.IsLineEnd(cursor.Position)) return;
                int next = line.SameIndent;
                if (next >= 0 && next <= owner.LastLine && session.lineInfoList[next].startsWithLineContinuation)
                {
                    if (next > cursor.Line + 1)
                    {
                        var body = new TextRange { begLine = cursor.Line + 1, endLine = next - 1 };
                        if (sub || cursor.Arguments == null)
                            cursor.Body ??= body;
                        else
                        {
                            var previous = cursor.Arguments.Value;
                            var child = previous.Cursor;
                            child.Body ??= body;
                            cursor.Arguments = cursor.Arguments with { Value = previous with { Cursor = child } };
                        }
                    }
                    cursor.Line = next;
                    cursor.Position = session.lineInfoList[next].lineBeg + 1;
                    return;
                }
                if (!context.MultilineParent || current?.Multiline == true) return;
                int after = line.EndOfBlock;
                if (after <= cursor.Line + 1 || after - 1 > owner.LastLine ||
                    session.lineInfoList[after].startsWithLineContinuation ||
                    LineContainsUnescapedCrlfOperator(text[line.lineBeg..(line.lineEnd + 1)], session.dict.CRLFoperator))
                    return;
                cursor.Body ??= new TextRange { begLine = cursor.Line + 1, endLine = after - 1 };
                cursor.Line = after - 1;
                cursor.Position = session.lineInfoList[cursor.Line].lineEnd + 1;
            }

            public bool NewLine(ref MatchCursor cursor)
            {
                if (!session.lineInfoList[cursor.Line].IsLineEnd(cursor.Position)) return false;
                do
                {
                    if (++cursor.Line > owner.LastLine) return false;
                } while (session.lineInfoList[cursor.Line].isEmpty);
                var next = session.lineInfoList[cursor.Line];
                cursor.Position = next.lineBeg_NoTrim + parentTabs;
                return cursor.Position <= next.lineEnd;
            }

            public bool AtClosing(ref MatchCursor cursor, string remaining)
            {
                int pos = cursor.Position;
                int tabs = session.lineInfoList[cursor.Line].tabCount;
                foreach (char expected in remaining)
                {
                    while (tabs > 0 && pos < text.Length && text[pos] == '\t')
                    {
                        tabs--;
                        pos++;
                    }
                    if (pos >= text.Length || text[pos++] != expected) return false;
                }
                return true;
            }

            public int BeginIteration(ref MatchCursor cursor)
            {
                cursor.Count++;
                return cursor.Position;
            }

            public bool Advanced(ref MatchCursor cursor, int before) => cursor.Position > before;

            public bool Parameter(ref MatchCursor cursor, int id)
            {
                if (session.Metrics != null) session.Metrics.ParameterCalls++;
                var parameter = grammar.Parameters[id];
                int pos = cursor.Position;
                var line = session.lineInfoList[cursor.Line];
                while (pos <= line.lineEnd && text[pos] == ' ') pos++;
                if (pos > line.lineEnd) return false;
                string suffix = parameter.Suffix;
                if (parameter.Repeated)
                {
                    int separator = suffix.Length == 0 ? -1 : session.FindSuffix(suffix, cursor.Position);
                    int close = parameter.Closing.Length == 0 ? -1 : session.FindSuffix(parameter.Closing, cursor.Position);
                    if (separator < 0 || (close >= 0 && close < separator))
                        suffix = close >= 0 ? parameter.Closing : "";
                }
                int limit = context.Limit;
                if (suffix.Length != 0)
                {
                    limit = session.FindSuffix(suffix, pos);
                    if (limit < 0 || limit >= text.Length - 1) return false;
                    if (limit > line.lineEnd && !current.Multiline && !context.MultilineParent &&
                        (line.SameIndent < 0 || !session.lineInfoList[line.SameIndent].startsWithLineContinuation) &&
                        line.EndOfBlock == -1) return false;
                }
                int depth = pos == context.Start ? context.Depth + 1 : 0;
                var argument = owner.Match(new Context(pos, cursor.Line, parameter.Group, depth, limit,
                    suffix.Length > 0, current.Stop, false, false, current.Multiline, suffix.StartsWith(' ')));
                if (argument == null || argument.End <= pos) return false;
                cursor.Arguments = new Capture(parameter.Name, argument, cursor.Arguments);
                cursor.Position = argument.End;
                cursor.Line = argument.LastLine;
                FollowBody(ref cursor, false);
                return true;
            }
        }
    }
}
