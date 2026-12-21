using m0.Foundation;
using System;
using System.Collections.Generic;

namespace m0.ZeroCode
{
    internal sealed partial class Text2GraphSessionFast
    {
        public class TextRange
        {
            public int begLine;
            public int endLine;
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
            Text2GraphSessionFast processing;

            public int endLine;

            public int lineNo;
            public LineInfo currentLineInfo;

            public string currentLineNoTabs;

            public IVertex lastAddedVertex;
            public IVertex lastAddedVertexParent;

            // First vertex added directly under the line parent. $NewLine hangs here,
            // not on the innermost atom (lastAddedVertex), so Graph2Text sees it
            // on the keyword base edge before the next statement.
            public IVertex lineParent;
            public IVertex lineRootVertex;

            public int newLineCount;

            public int memory_tabCount = -1;
            public bool can_initialize_memory_tabCount = true;

            public Dictionary<object, TextRange> subTextRanges;

            public ParsingStack(Text2GraphSessionFast session, int begLine, int lastLine)
            {
                processing = session;
                endLine = lastLine;

                lineNo = begLine - 1;

                subTextRanges = new Dictionary<object, TextRange>();
            }

            public ParsingStack(ParsingStack _parentStack)
            {
                processing = _parentStack.processing;

                endLine = _parentStack.endLine;

                lineNo = _parentStack.lineNo;
                currentLineInfo = _parentStack.currentLineInfo;

                currentLineNoTabs = _parentStack.currentLineNoTabs;

                memory_tabCount = _parentStack.memory_tabCount;

                can_initialize_memory_tabCount = _parentStack.can_initialize_memory_tabCount;

                subTextRanges = _parentStack.subTextRanges;
            }
            public int NextLineAtSameIndent() => currentLineInfo.SameIndent;

            public int EndOfNestedBlock() => currentLineInfo.EndOfBlock;

            HashSet<LineInfo> lineInfosThatResultedNewLine;

            public bool ParseNextLine()
            {
                while (lineNo < endLine)
                {
                    GoToLine(lineNo + 1);
                    if (!currentLineInfo.isEmpty)
                        return true;
                    if ((lineInfosThatResultedNewLine ??= new()).Add(currentLineInfo))
                        newLineCount++;
                }
                return false;
            }

            public bool GoToLine(int newLineNo)
            {
                if (newLineNo > endLine)
                    return false;

                currentLineInfo = processing.lineInfoList[newLineNo];

                lineNo = newLineNo;

                currentLineNoTabs = currentLineInfo.isEmpty ? "" :
                    currentLineInfo.Content ??= processing.text[currentLineInfo.lineBeg..(currentLineInfo.lineEnd + 1)];
                return true;
            }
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

        private void MoveParsingStackForwardToConsumedPosition(ParsingStack stack, int end)
        {
            if (end <= stack.currentLineInfo.lineEnd_NoTrim + 1)
                return;
            int low = stack.lineNo, high = lineInfoList.Count;
            while (low + 1 < high)
            {
                int middle = (low + high) / 2;
                if (lineInfoList[middle].lineBeg_NoTrim < end)
                    low = middle;
                else
                    high = middle;
            }
            if (low > stack.lineNo)
                stack.GoToLine(low);
        }
        public class LineInfo
        {
            public int tabCount;
            public bool startsWithLineContinuation;
            public int lineBeg;
            public int lineEnd;

            public int lineBeg_NoTrim;
            public int lineEnd_NoTrim;
            public bool isEmpty;
            public string Content;
            public bool InvalidLiteral;
            public List<string> ExplicitTypes;
            public int SameIndent = -1;
            public int EndOfBlock = -1;

            public int PositionAfterParentTabs(ParsingStack stack)
            {
                return lineBeg_NoTrim + stack.memory_tabCount;
            }
            public bool IsLineEnd(int pos) => pos == lineEnd + 1 || pos == lineEnd_NoTrim + 1;
        }

        private void PrepareLines()
        {
            lineInfoList = new List<LineInfo>();
            var ancestors = new Stack<LineInfo>();
            for (int start = 0; start < text.Length;)
            {
                int end = text.AsSpan(start).IndexOfAny('\r', '\n');
                if (end < 0) break;
                end += start;
                int content = start;
                while (content < end && text[content] == '\t') content++;
                int tabs = content - start;
                while (content < end && text[content] is ' ' or '\t') content++;
                int last = end - 1;
                while (last >= content && text[last] is ' ' or '\t') last--;
                bool empty = last < content;
                var line = new LineInfo
                {
                    lineBeg_NoTrim = start,
                    lineEnd_NoTrim = Math.Max(start, end - 1),
                    lineBeg = content,
                    lineEnd = Math.Max(start, last),
                    isEmpty = empty,
                    tabCount = empty ? 0 : tabs,
                    startsWithLineContinuation = !empty && text[content] == dict.LineContinuationPrefix
                };
                lineInfoList.Add(line);
                if (!empty && dict.NextAtomMeta != null)
                {
                    while (ancestors.TryPeek(out var top) && top.tabCount >= tabs) ancestors.Pop();
                    if (ancestors.TryPeek(out var parent) && text[content] == dict.CodeGraphVertexPrefix[0])
                        IndexExplicitType(parent, text.AsSpan(content, last - content + 1));
                    ancestors.Push(line);
                }
                start = end + 1;
                if (start < text.Length && text[end] == '\r' && text[start] == '\n') start++;
            }
            // Each candidate can ask about the same block many times.
            var next = new Dictionary<int, int>();
            var stops = new Stack<int>();
            for (int i = lineInfoList.Count - 1; i >= 0; i--)
            {
                var line = lineInfoList[i];
                line.SameIndent = next.GetValueOrDefault(line.tabCount, -1);
                next[line.tabCount] = i;
                while (stops.TryPeek(out int index) && lineInfoList[index].tabCount > line.tabCount)
                    stops.Pop();
                if (stops.TryPeek(out int stop) && stop > i + 1) line.EndOfBlock = stop;
                stops.Push(i);
            }
        }

        // Raw vertices have no keyword template. Look ahead only at direct $Is
        // children so the owner is known before adding the first incoming edge.
        private void IndexExplicitType(LineInfo parent, ReadOnlySpan<char> line)
        {
            if (!line.StartsWith(dict.CodeGraphVertexPrefix) || !line.EndsWith(dict.CodeGraphVertexSuffix) ||
                line.Length < dict.CodeGraphVertexPrefix.Length + dict.CodeGraphVertexSuffix.Length + 6) return;
            var body = line[dict.CodeGraphVertexPrefix.Length..^dict.CodeGraphVertexSuffix.Length].Trim();
            int split = body.IndexOf("::");
            if (split < 2 || body[0] != dict.CodeGraphLinkPrefix) return;
            var meta = body[1..split].TrimEnd();
            if (!meta.SequenceEqual("$Is") && !meta.SequenceEqual(@"System\Meta\Base\$Is")) return;
            var target = body[(split + 2)..].TrimStart();
            if (target.Length > 1 && target[0] == dict.CodeGraphLinkPrefix)
                (parent.ExplicitTypes ??= new()).Add(target[1..].ToString());
        }
    }
}
