using m0.Foundation;
using m0.Graph;
using m0.Util;
using m0.ZeroTypes;
using System;
using System.Collections.Generic;

namespace m0.ZeroCode
{
    internal sealed partial class Text2GraphSessionFast
    {
        private Dictionary<IVertex, IVertex> sequenceTails = new(ReferenceEqualityComparer.Instance);
        private HashSet<Candidate> expandedLocalRoots = new();
        IVertex AddKeywordVertex(ParsingStack s, IVertex parent, Candidate candidate)
        {
            return EmitPattern(s, parent, candidate, candidate.keywordVertex, null, 0, null);
        }

        private IVertex EmitPattern(ParsingStack stack, IVertex parent, Candidate candidate,
            IVertex template, IVertex argumentMeta, int argumentIndex, IEdge localRoot,
            bool argumentIsInstruction = false)
        {
            IVertex result = null;
            foreach (var member in dict.Templates[template])
            {
                IEdge edge = member.Edge;
                int first = !member.Repeated && member.RepeatedChild ? argumentIndex : 0;
                int end = member.Repeated ? candidate.multiParameterCount : first + 1;
                for (int index = first; index < end; index++)
                {
                    IVertex meta = edge.Meta.Value switch
                    {
                        "(?<ANY>)" => argumentMeta ?? edge.Meta,
                        "(?<LAST>)" => lastAddedVertex,
                        _ => edge.Meta
                    };
                    bool link = ReferenceEquals(meta, edge.Meta) ? member.Link : VertexOperations.IsLink_OldVersion(meta);
                    object value = member.Parameter switch
                    {
                        null => link ? edge.To : edge.To.Value,
                        "ANY" when !link => "",
                        _ => candidate.parameters[member.Parameter][index]
                    };

                    // A named block gets its vertex from the name argument and
                    // its $Is from the surrounding block template. Propagate the
                    // type before creating the vertex, not after emitting $Is.
                    bool instruction = dict.IsInstruction(edge.To) ||
                        (argumentIsInstruction && edge.Meta.Value is "(?<ANY>)");
                    if (value is Candidate child)
                        result = EmitPattern(stack, parent, child, child.keywordVertex, meta, 0, null, instruction);
                    else if (value is IVertex target)
                        result = AddEdge(stack, parent, meta, target).To;
                    else if (localRoot != null && GraphUtil.GetValueAndCompareStrings(meta, "(?<ANY>)"))
                    {
                        if (value != null && !GeneralUtil.CompareStrings("", value))
                            parent.Value = value;
                        result = parent;
                    }
                    else if (!member.LocalRoot || candidate.LocalRootNext != null)
                    {
                        result = AddVertex(stack, parent, meta, value, instruction);
                        if (value is not "$Empty") lastAddedVertex = result;
                    }

                    if (member.LocalRoot && candidate.LocalRootNext is Candidate next && expandedLocalRoots.Add(candidate))
                        EmitPattern(stack, result, next, next.keywordVertex, null, 0, edge);
                    if (link || result == null) continue;
                    stack.subTextRanges.Remove(candidate, out var range);
                    EmitPattern(stack, result, candidate, edge.To, null, index, null);
                    // The keyword has already emitted its operands. Only its
                    // indented SUB range remains, not the header or continuation.
                    if (range != null) ProcessTextPart(result, range.begLine, range.endLine);
                }
            }
            return result;
        }

        private int FindMetaSeparator(string s)
        {
            if (s.Length == 0 || s[0] == dict.NewVertexPrefix) return -1;
            int split = s.IndexOf("::", StringComparison.Ordinal);
            if (split < 0 || !s.AsSpan(0, split).Contains(dict.EscapedSequencePrefix)) return split;
            bool quoted = false;
            for (int i = 0; i < s.Length - 1; i++)
            {
                if (quoted && s[i] == dict.EscapeCharacter) i++;
                else if (quoted && s[i] == dict.EscapedSequenceSuffix) quoted = false;
                else if (s[i] == dict.EscapedSequencePrefix) quoted = true;
                else if (!quoted && s[i] == ':' && s[i + 1] == ':') return i;
            }
            return -1;
        }

        static bool CanHangNewLine(IVertex vertex)
        {
            return vertex != null && !(vertex is ToVertexMock);
        }

        void AddNewLines(ParsingStack s)
        {
            if (s.newLineCount != 0)
            {
                IVertex toAdd = null;

                // ToVertexMock has no (IStore) constructor. AddVertexAndReturnEdge
                // would throw MissingMethodException. A link line keeps lineRoot null
                // and hangs $NewLine on the real parent, as before.
                if (CanHangNewLine(s.lineRootVertex))
                    toAdd = s.lineRootVertex;
                else if (CanHangNewLine(s.lastAddedVertex))
                    toAdd = s.lastAddedVertex;
                else if (CanHangNewLine(s.lastAddedVertexParent))
                    toAdd = s.lastAddedVertexParent;

                if (toAdd != null)
                    for (int x = 0; x < s.newLineCount; x++)
                        RememberTextualChildEdge(toAdd, toAdd.AddVertexAndReturnEdge(newLineMeta, ""));

                s.newLineCount = 0;
            }
        }

        IVertex AddVertex(ParsingStack s, IVertex baseVertex, IVertex meta, object val, bool typedInstruction = false)
        {
            s.lastAddedVertexParent = baseVertex;

            if (meta != null && GeneralUtil.CompareStrings("(?<ANY>)", meta.Value))
                meta = MinusZero.Instance.Empty;

            if (baseVertex is ToVertexMock)
                return null;

            IVertex owner = baseVertex;
            bool instruction = (meta == null || meta == MinusZero.Instance.Empty) &&
                (typedInstruction || (s.lineRootVertex == null && baseVertex == s.lineParent &&
                    HasExplicitInstructionType(s.currentLineInfo)));
            if (instruction && sequenceTails.TryGetValue(baseVertex, out IVertex tail))
            {
                owner = tail;
                meta = dict.NextAtomMeta;
            }
            IEdge newEdge = owner.AddVertexAndReturnEdge(meta, val);
            RememberTextualChildEdge(owner, newEdge);
            if (instruction)
                sequenceTails[baseVertex] = newEdge.To;

            s.lastAddedVertex = newEdge.To;

            if (s.lineRootVertex == null && baseVertex == s.lineParent && CanHangNewLine(newEdge.To))
                s.lineRootVertex = newEdge.To;

            return s.lastAddedVertex;
        }

        private bool HasExplicitInstructionType(LineInfo line)
        {
            if (line.ExplicitTypes == null) return false;
            foreach (string path in line.ExplicitTypes)
                if (dict.instructions_HasNextEdge.Contains(ResolveLink(new ToVertexMock(path, null))))
                    return true;
            return false;
        }

        IEdge AddEdge(ParsingStack s, IVertex baseVertex, IVertex meta, IVertex to)
        {
            s.lastAddedVertexParent = baseVertex;
            s.lastAddedVertex = null;

            if (meta != null && GeneralUtil.CompareStrings("(?<ANY>)", meta.Value))
                meta = MinusZero.Instance.Empty;

            IEdge newEdge = baseVertex.AddEdge(meta, to);
            RememberTextualChildEdge(baseVertex, newEdge);

            if (s.lineRootVertex == null && baseVertex == s.lineParent && CanHangNewLine(newEdge.To))
                s.lineRootVertex = newEdge.To;

            return newEdge;
        }

        IVertex ProcessLine(ParsingStack s, IVertex lineOwner)
        {
            AddNewLines(s);

            s.lineParent = lineOwner;
            s.lineRootVertex = null;

            string line = s.currentLineNoTabs;
            if (line.Length == 0) return null;
            var matches = TryIfIsKeywordLine(s);
            if (s.currentLineInfo.InvalidLiteral) return SyntaxError(s, lineOwner);
            if (matches != null)
                return AddKeywordVertex(s, lineOwner, matches[0]);
            if (!line.StartsWith(dict.CodeGraphVertexPrefix, StringComparison.Ordinal) ||
                !line.EndsWith(dict.CodeGraphVertexSuffix, StringComparison.Ordinal) ||
                line.Length < dict.CodeGraphVertexPrefix.Length + dict.CodeGraphVertexSuffix.Length)
                return SyntaxError(s, lineOwner);

            string body = line[dict.CodeGraphVertexPrefix.Length..^dict.CodeGraphVertexSuffix.Length].Trim();
            int split = FindMetaSeparator(body);
            IVertex meta = null;
            if (split >= 0)
            {
                string name = body[..split].TrimEnd();
                body = body[(split + 2)..].TrimStart();
                if (name.Length == 0 || body.Length == 0) return SyntaxError(s, lineOwner);
                meta = CreateLink(ZeroCodeCommon.stringFromLinkString(dict, name, false), lineOwner);
            }
            if (body.Length == 0) return AddEdge(s, lineOwner, meta, CreateLink("", lineOwner)).To;
            if (body[0] == dict.NewVertexPrefix)
            {
                if (LiteralEnd(body, 0, body.Length) != body.Length) return SyntaxError(s, lineOwner);
                return AddVertex(s, lineOwner, meta, ZeroCodeCommon.stringFromNewVertexString(dict, body));
            }
            return AddEdge(s, lineOwner, meta, CreateLink(ZeroCodeCommon.stringFromLinkString(dict, body, false), lineOwner)).To;
        }

        private IVertex SyntaxError(ParsingStack stack, IVertex parent)
        {
            AddError(stack.lineNo, "SYNTAX ERROR");
            return AddVertex(stack, parent, null, "SYNTAX ERROR");
        }

        private void ProcessTextPart(IVertex owner, int begLine, int endLine)
        {
            var stack = new ParsingStack(this, begLine, endLine);
            if (!stack.ParseNextLine()) return;
            var blocks = new Stack<(int Indent, IVertex Owner)>();
            blocks.Push((stack.currentLineInfo.tabCount, owner));
            var previous = ProcessLine(stack, owner);
            while (stack.ParseNextLine())
            {
                int indent = stack.currentLineInfo.tabCount;
                if (indent > blocks.Peek().Indent)
                    blocks.Push((indent, previous));
                while (blocks.Count > 1 && blocks.Peek().Indent > indent)
                    blocks.Pop();
                if (blocks.Peek().Indent != indent || blocks.Peek().Owner == null)
                {
                    AddError(stack.lineNo, "SYNTAX ERROR");
                    continue;
                }
                previous = ProcessLine(stack, blocks.Peek().Owner);
            }
            AddNewLines(stack);
        }
    }
}
