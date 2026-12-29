using m0.Foundation;
using m0.Graph;
using m0.Util;
using m0.ZeroCode.Helpers;
using m0.ZeroTypes;
using System;
using System.Collections.Generic;
using System.Linq;

namespace m0.ZeroCode
{
    public sealed class Text2GraphProcessingFast
    {
        private readonly DictionariesForText2GraphProcessingFast language;

        public Text2GraphProcessingFast(IVertex formalTextLanguage) =>
            language = DictionariesForText2GraphProcessingFast.Get(formalTextLanguage);

        // Loading an import can re-enter the parser while this call is still matching.
        public IVertex Process(IEdge baseEdge, string text, CodeRepresentationEnum mode, out IEdge rootEdge_new) =>
            new Text2GraphSessionFast(language).Process(baseEdge, text, mode, out rootEdge_new);

        internal static void RetryAllDeferredVertexLinks() => Text2GraphSessionFast.RetryAllDeferredVertexLinks();
    }

    internal sealed partial class Text2GraphSessionFast
    {
        private readonly DictionariesForText2GraphProcessingFast dict;
        internal Text2GraphSessionFast(DictionariesForText2GraphProcessingFast language)
        {
            dict = language;
        }
        private IVertex lastAddedVertex;
        private IVertex errorList;
        private IVertex baseVertex;
        private IVertex processBaseEdgeTo;
        private Dictionary<IVertex, List<IEdge>> textualChildrenOrderByParent;
        private string text;
        private List<LineInfo> lineInfoList;
        private IVertex newLineMeta;

        private IVertex Process_EdgeOneLine(IEdge inputEdge, string sourceText, out IEdge rootEdge_new)
        {
            ImportScope scope = CaptureImports(inputEdge);

            string vertexAndManyLines = MinusZero.Instance.DefaultFormalTextGenerator.Generate(inputEdge, CodeRepresentationEnum.EdgeAndManyLines);

            MultiLineString mls = new MultiLineString(vertexAndManyLines);

            mls.Lines[1] = sourceText + "\r\n";

            return ProcessEdgeAndManyLines(inputEdge, mls.ToString(), scope, out rootEdge_new);
        }

        // used by ZeroUML diagram representation
        private IVertex Process_LinearizedManyLines(IEdge inputEdge, string sourceText, out IEdge rootEdge_new)
        {
            processBaseEdgeTo = inputEdge.To;
            ImportScope scope = CaptureImports(inputEdge);

            IEdge fragmentParent = m0.MinusZero.Instance.CreateTempEdge();

            fragmentParent.To.AddEdge(inputEdge.Meta, inputEdge.To);

            IVertex returnedVertex = ProcessVertexAndManyLines(
                fragmentParent, WithParent("\"\"", sourceText), scope, linearizedImports: true);

            IEdge parsedRootEdge = fragmentParent.To.First();

            if (inputEdge.Meta == MinusZero.Instance.Empty)
                rootEdge_new = parsedRootEdge;
            else
                rootEdge_new = inputEdge.From.AddEdge(inputEdge.Meta, parsedRootEdge.To);

            inputEdge.From.DeleteEdge(inputEdge);

            return returnedVertex;
        }

        private static string WithParent(string firstLine, string body) =>
            firstLine + "\r\n\t" + body.Replace("\r\n", "\r\n\t");

        // used by ZeroUML diagram representation
        private IVertex Process_EdgeAndManyLines(IEdge inputEdge, string sourceText, out IEdge rootEdge_new)
        {
            ImportScope scope = CaptureImports(inputEdge);
            return ProcessEdgeAndManyLines(inputEdge, sourceText, scope, out rootEdge_new);
        }

        private IVertex ProcessEdgeAndManyLines(IEdge inputEdge, string sourceText, ImportScope scope, out IEdge rootEdge_new)
        {
            processBaseEdgeTo = inputEdge.To;

            IEdge parentEdge = m0.MinusZero.Instance.CreateTempEdge();

            parentEdge.To.AddEdge(inputEdge.Meta, inputEdge.To);

            // The synthetic parent adds a tab above the original edge and its body.
            IVertex returnedVertex = ProcessVertexAndManyLines(parentEdge, WithParent("\"\"", sourceText), scope, importIndent: 2);

            rootEdge_new = parentEdge.To.OutEdges.FirstOrDefault();

            MoveInEdgesFromOneVertexToAnother(inputEdge, rootEdge_new);

            return returnedVertex;
        }

        private IVertex Process_VertexAndManyLines(IEdge inputEdge, string sourceText)
        {
            processBaseEdgeTo = inputEdge.To;
            ImportScope scope = CaptureImports(inputEdge);
            return ProcessVertexAndManyLines(inputEdge, sourceText, scope);
        }

        private IVertex ProcessVertexAndManyLines(IEdge inputEdge, string sourceText, ImportScope scope,
            int importIndent = 1, bool linearizedImports = false)
        {
            baseVertex = inputEdge.To;

            errorList = MinusZero.Instance.CreateTempVertex();
            ResetTextualChildrenOrder();

            IndexPreviousGraph();

            text = sourceText + "\r\n";

            PrepareLines();

            // A linearized fragment can contain one explicit root with a body, or
            // several sibling entries under the synthetic parent.
            if (linearizedImports && lineInfoList.Count(line =>
                !line.isEmpty && !line.startsWithLineContinuation && line.tabCount == 1) == 1 &&
                lineInfoList.Any(line => !line.isEmpty && !line.startsWithLineContinuation && line.tabCount == 2))
                importIndent = 2;

            PrepareImportList(scope, importIndent);
            ResolveDeferredVertexLinks();

            GraphUtil.DeleteEdgeByMeta(baseVertex, "$ParseRoot");
            GraphUtil.DeleteEdgeByMeta(baseVertex, "$ParseArtefacts");

            IVertex System = GraphUtil.GetQueryOutFirst(MinusZero.Instance.Root, null, "System");

            IVertex Meta = GraphUtil.GetQueryOutFirst(System, null, "Meta");
            IVertex Base = GraphUtil.GetQueryOutFirst(Meta, null, "Base");
            newLineMeta = GraphUtil.GetQueryOutFirst(Base, null, "$NewLine");

            IVertex parseRootMeta = GraphUtil.GetQueryOutFirst(Base, null, "$ParseRoot");

            parseRoot = baseVertex.AddVertex(parseRootMeta, "");

            long phase = Metrics?.Begin() ?? 0;
            if (string.IsNullOrWhiteSpace(sourceText) &&
                dict.emptyKeywordByGroups.TryGetValue("", out var emptyKeywords) && emptyKeywords.Count > 0)
            {
                // In ZeroCode a blank query selects all outgoing edges. Emit the
                // language's bare atom just like a query with a value, but unfiltered.
                var stack = new ParsingStack(this, 0, lineInfoList.Count - 1);
                stack.GoToLine(0);
                stack.lineParent = parseRoot;
                var candidates = CreateSpecialKeyword(stack, "", 0, SpecialKeywordType.EmptyKeyword,
                    possible_newVertexKeyword: null, possible_emptyKeyword: emptyKeywords, possible_linkKeyword: null);
                AddKeywordVertex(stack, parseRoot, candidates[0]);
            }
            else
                ProcessTextPart(parseRoot, 0, lineInfoList.Count - 1);
            if (Metrics != null) Metrics.Mark(ref phase, ref Metrics.BuildTicks);
            if (parseRoot.OutEdgesRaw.Count == 0 && !errorList.Any())
                AddError(0, "SYNTAX ERROR");

            if (!errorList.Any() && parseRoot.OutEdgesRaw.Count != 0)
            {
                ResolvePendingImportsAfterParse();

                ResolveGraphLinks();
                if (Metrics != null) Metrics.Mark(ref phase, ref Metrics.LinksTicks);
                ResolveDeferredVertexLinks();
                if (Metrics != null) Metrics.Mark(ref phase, ref Metrics.DeferredTicks);
                RestoreOutgoingEdgesToTextualOrder();
                if (Metrics != null) Metrics.Mark(ref phase, ref Metrics.OrderTicks);
                RetargetSelfMetaLinksInNewGraph();

                MoveInEdgesComingFromOutsideOfSubGraphToParseRoot();

                MoveTriggersToParseRoot();

                DeleteAllEdgesFromBaseVertex();

                MoveAllParseRootEdgesToBaseVertex();
                InvalidateLanguageDictionariesAfterReparse();
                if (Metrics != null) Metrics.Mark(ref phase, ref Metrics.ReplaceTicks);
            }
            else
            {
                IVertex ParseArtefacts = GraphUtil.GetQueryOutFirst(Base, null, "$ParseArtefacts");
                baseVertex.AddEdge(ParseArtefacts, errorList);
            }

            return errorList;
        }

        // used by ZeroUML diagram representation
        private IVertex Process_ManyLinesExcludingParent(IEdge inputEdge, string sourceText)
        {
            processBaseEdgeTo = inputEdge.To;
            ImportScope scope = CaptureImports(inputEdge);

            var successors = dict.NextAtomMeta == null ? Array.Empty<IEdge>() :
                GraphUtil.GetQueryOut(inputEdge.To, dict.NextAtomMeta.Value, null)
                    .Where(e => ReferenceEquals(e.Meta, dict.NextAtomMeta) && ReferenceEquals(e.From, inputEdge.To))
                    .ToArray();
            // The continuation belongs to the enclosing block. Keep it alive even
            // when the edited vertex owns its only incoming edge.
            foreach (var edge in successors)
            {
                edge.To.AddExternalReference();
                inputEdge.To.DeleteEdge(edge);
            }
            try
            {
                string first = MinusZero.Instance.DefaultFormalTextGenerator.Generate(
                    inputEdge, CodeRepresentationEnum.EdgeOneLine);
                return ProcessVertexAndManyLines(inputEdge, WithParent(first, sourceText), scope);
            }
            finally
            {
                foreach (var edge in successors)
                {
                    inputEdge.To.AddEdge(edge.Meta, edge.To);
                    edge.To.RemoveExternalReference();
                }
            }
        }

        private ImportScope CaptureImports(IEdge originalEdge) =>
            ImportScope.Capture(dict, originalEdge.To, includeOrigin: false, restrictToLanguageMetas: true);

        public IVertex Process(IEdge inputEdge, string sourceText, CodeRepresentationEnum codeRepresentation, out IEdge rootEdge_new)
        {
            rootEdge_new = null;
            processBaseEdgeTo = inputEdge.To;

            try
            {
                sourceText = sourceText.ReplaceLineEndings("\r\n");
                switch (codeRepresentation)
                {
                    case CodeRepresentationEnum.EdgeOneLine: return Process_EdgeOneLine(inputEdge, sourceText, out rootEdge_new);

                    case CodeRepresentationEnum.EdgeAndManyLines: return Process_EdgeAndManyLines(inputEdge, sourceText, out rootEdge_new);

                    case CodeRepresentationEnum.VertexAndManyLines: return Process_VertexAndManyLines(inputEdge, sourceText);

                    case CodeRepresentationEnum.LinearizedManyLines: return Process_LinearizedManyLines(inputEdge, sourceText, out rootEdge_new);

                    case CodeRepresentationEnum.ManyLinesExcludingParent: return Process_ManyLinesExcludingParent(inputEdge, sourceText);
                }

                return null;
            }
            catch (Exception ex)
            {
                UserInteractionUtil.ShowException(
                    "Text2GraphSessionFast.Process",
                    ex.GetType().ToString() + " : " + ex.Message + "\n" + ex.StackTrace,
                    ExceptionLevelEnum.Error);

                return null;
            }
            finally
            {
                // A deferred link can keep the resolution context alive after Process.
                ReleaseResolutionScratch();
                memo = null;
                text = null;
                suffixSearches = null;
                lineInfoList = null;
                sequenceTails = null;
                expandedLocalRoots = null;
                SubGraphPreProcessing = null;
                oldLinkTargetVertices = newParsedGraphVertices = null;
            }
        }

        // Keyword tables and default imports cache vertices from Base and ZeroUML.
        // After those graphs are replaced, later parses must rebuild the cache.
        void InvalidateLanguageDictionariesAfterReparse()
        {
            if (SubGraphPreProcessing == null ||
                SubGraphPreProcessing.Count <= 1 ||
                dict?.FormalTextLanguageVertex == null)
                return;

            Text2GraphProcessingCompiled.Invalidate(dict.FormalTextLanguageVertex);
            DictionariesForFormalTextLanguageFactory.Evict(dict.FormalTextLanguageVertex);
            DictionariesForFormalTextLanguageFactoryFast.Evict(dict.FormalTextLanguageVertex);
            Text2GraphProcessing.RefreshCachedMetaVertices();
            ZeroCodeEngine.InvalidateGenerators();
        }
    }
}
