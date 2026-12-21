using m0.Foundation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace m0.ZeroCode
{
    internal sealed partial class Text2GraphSessionFast
    {
        internal enum MatchState { Literal, Parameter, Waiting, Matched }

        // Shared per language. The offsets are in the normalized template, never
        // in the user's text. Only the candidate cursor changes while matching.
        internal sealed class Pattern
        {
            internal readonly IVertex Vertex;
            internal readonly string Text;
            internal readonly Dictionary<int, Parameter> Parameters = new();
            internal readonly Dictionary<int, Repetition> Repetitions = new();
            internal readonly record struct Parameter(string Name, string Filter, string Suffix, int End);
            internal sealed record Repetition(string Body, string Separator, string Closing,
                int Start, int End, string Remaining);

            internal Pattern(IVertex definition)
            {
                Vertex = definition;
                var tokens = ZeroCodeUtil.TokenizeKeyword((string)definition.Value, true);
                Text = string.Concat(tokens.Select(t => ZeroCodeUtil.IsStringOnlyWhiteSpaces(t) ? t : t.Trim(' ')));
                for (int i = 0; i < Text.Length; i++)
                {
                    if (Text[i] != '(') continue;
                    if (Text.AsSpan(i).StartsWith("(?<"))
                    {
                        int close = Text.IndexOf(">)", i + 3, StringComparison.Ordinal);
                        if (close < 0) continue;
                        string name = Text[(i + 3)..close];
                        int split = name.LastIndexOf('_');
                        Parameters.Add(i, new Parameter(name, split < 0 ? "" : name[(split + 1)..],
                            LiteralAfter(close + 2), close + 2));
                        i = close + 1;
                    }
                    else if (Text.AsSpan(i).StartsWith("(*"))
                    {
                        int start = i + 2;
                        string separator = "";
                        if (Text.AsSpan(start).StartsWith("(+"))
                        {
                            int close = Text.IndexOf("+)", start + 2, StringComparison.Ordinal);
                            if (close < 0) continue;
                            separator = Text[(start + 2)..close];
                            start = close + 2;
                        }
                        int end = Text.IndexOf("*)", start, StringComparison.Ordinal);
                        if (end <= start) continue;
                        Repetitions.Add(i, new Repetition(Text[start..end] + separator, separator,
                            LiteralAfter(end + 2), start, end + 2, Text[(end + 2)..]));
                    }
                }
            }

            private string LiteralAfter(int start)
            {
                int end = start;
                while (end < Text.Length && !Text.AsSpan(end).StartsWith("(?<") && !Text.AsSpan(end).StartsWith("(*"))
                    end++;
                return Text[start..end];
            }
        }

        internal sealed class Candidate
        {
            private readonly Text2GraphSessionFast session;
            private readonly Pattern pattern;
            internal IVertex keywordVertex => pattern.Vertex;
            internal string keyword => pattern.Text;
            internal MatchState state;
            internal int currentPositionInKeyword;
            internal int waitingUntilPositionInText;
            internal int matchedOnPositionInText;
            internal string currentlyProcessedParameterName;
            internal string ParameterFilter;
            internal string afterParameterString;
            internal int multiParameterCount;
            private Dictionary<string, List<object>> captures;
            internal Dictionary<string, List<object>> parameters => captures ??= new();
            internal Candidate LocalRootNext;
            internal object lastAddedParameter;
            internal bool isCurrentlyProcessedSubParameter;
            private Pattern.Repetition repeated;
            private int repeatedPosition;
            private bool skippedSpace;

            internal Candidate(Pattern template, Text2GraphSessionFast owner)
            {
                pattern = template;
                session = owner;
            }

            private bool AtClosingLiteral(int position, int tabs)
            {
                foreach (char expected in repeated.Remaining)
                {
                    while (tabs > 0 && position < session.text.Length && session.text[position] == '\t')
                    {
                        tabs--;
                        position++;
                    }
                    if (position >= session.text.Length || session.text[position++] != expected) return false;
                }
                return true;
            }

            internal bool AtParameter(ParsingStack stack, int position)
            {
                if (repeated == null && keyword[currentPositionInKeyword] == '(' &&
                    pattern.Repetitions.TryGetValue(currentPositionInKeyword, out repeated))
                {
                    if (AtClosingLiteral(position, stack.currentLineInfo.tabCount))
                    {
                        currentPositionInKeyword = repeated.End;
                        repeated = null;
                    }
                    else
                    {
                        repeatedPosition = 0;
                        multiParameterCount++;
                    }
                }
                if (repeated != null) return repeated.Body.AsSpan(repeatedPosition).StartsWith("(?<");
                isCurrentlyProcessedSubParameter = BeforeSub(position);
                return !isCurrentlyProcessedSubParameter && currentPositionInKeyword < keyword.Length &&
                    keyword[currentPositionInKeyword] == '(' && pattern.Parameters.ContainsKey(currentPositionInKeyword);
            }

            internal bool MatchesCharacter(ParsingStack stack, int position)
            {
                skippedSpace = false;
                if (position >= session.text.Length) return false;
                if (repeated != null &&
                    (repeatedPosition == repeated.Body.Length - repeated.Separator.Length ||
                     (multiParameterCount > 1 && repeatedPosition == 0)) &&
                    AtClosingLiteral(position, stack.currentLineInfo.tabCount))
                {
                    currentPositionInKeyword = repeated.End;
                    repeated = null;
                    return true;
                }
                if (repeated == null && currentPositionInKeyword >= keyword.Length) return false;
                char expected = repeated == null ? keyword[currentPositionInKeyword] : repeated.Body[repeatedPosition];
                if (session.text[position] == expected) return true;
                skippedSpace = session.text[position] == ' ';
                return skippedSpace;
            }

            internal void BeginParameter(int position)
            {
                var parameter = pattern.Parameters[repeated == null ? currentPositionInKeyword : repeated.Start + repeatedPosition];
                currentlyProcessedParameterName = parameter.Name;
                ParameterFilter = parameter.Filter;
                state = MatchState.Parameter;
                if (repeated == null)
                {
                    currentPositionInKeyword = parameter.End;
                    afterParameterString = parameter.Suffix;
                    return;
                }
                int end = parameter.End - repeated.Start;
                string tail = repeated.Body[end..(repeated.Body.Length - repeated.Separator.Length)];
                string separator = tail + repeated.Separator;
                string closing = tail + repeated.Closing;
                int left = separator.Length == 0 ? -1 : session.FindSuffix(separator, position);
                int right = closing.Length == 0 ? -1 : session.FindSuffix(closing, position);
                afterParameterString = left >= 0 && (right < 0 || left <= right) ? separator : right >= 0 ? closing : "";
                repeatedPosition = end;
                if (repeatedPosition == repeated.Body.Length) repeated = null;
            }

            private bool BeforeSub(int position) =>
                currentPositionInKeyword + 9 <= keyword.Length && keyword[currentPositionInKeyword + 1] == '(' &&
                keyword.AsSpan(currentPositionInKeyword + 1).StartsWith("(?<SUB>)") && session.text[position] != ' ';

            internal bool NextPatternCharacterIsNewline()
            {
                if (state != MatchState.Literal) return false;
                string template = repeated?.Body ?? keyword;
                int at = repeated == null ? currentPositionInKeyword : repeatedPosition;
                return at < template.Length && template[at] is '\r' or '\n';
            }

            internal void Advance(int position)
            {
                if (BeforeSub(position)) currentPositionInKeyword += 9;
                else if (!skippedSpace)
                {
                    if (repeated == null) currentPositionInKeyword++;
                    else if (++repeatedPosition == repeated.Body.Length) repeated = null;
                }
            }

            internal void AddParameter(string name, object value)
            {
                if (!parameters.TryGetValue(name, out var values))
                    parameters.Add(name, values = new());
                values.Add(value);
                lastAddedParameter = value;
            }
        }
    }
}
