using m0.Foundation;
using m0.Graph;
using System;
using System.Collections.Generic;

namespace m0.ZeroCode
{
    internal sealed partial class Text2GraphSessionFast
    {
        List<Candidate> TryIfIsKeywordLine(ParsingStack s) =>
            Metrics == null ? RecognizeLine(s) : RecognizeMeasuredLine(s);

        private List<Candidate> RecognizeLine(ParsingStack s)
        {
            List<Candidate> examinedKeywords;

            if (s.currentLineInfo.lineBeg >= text.Length)
                return null;

            if (!s.currentLineNoTabs.StartsWith(dict.CodeGraphVertexPrefix, StringComparison.Ordinal)
                || !s.currentLineNoTabs.EndsWith(dict.CodeGraphVertexSuffix, StringComparison.Ordinal))
            {
                if (Compiled != null) return Compiled.Recognize(s);

                string link;

                int tryPos = 0;

                MatchKeyword(s, s.currentLineInfo.lineBeg, s.currentLineInfo.lineBeg, 0, text.Length - 1, text.Length - 1, false, false, out examinedKeywords, out link, true, ref tryPos, false, null, "", false);

                if (examinedKeywords.Count > 0)
                    return examinedKeywords;
                return null;
            }
            else
                return null;
        }

        enum SpecialKeywordType { EmptyKeyword, NewVertexKeyword, LinkKeyword }

        IList<Candidate> CreateSpecialKeyword(ParsingStack s, object value, int matchedOnPositionInText, SpecialKeywordType type, IList<IVertex> possible_newVertexKeyword, IList<IVertex> possible_emptyKeyword, IList<IVertex> possible_linkKeyword)
        {
            List<Candidate> ktdListToReturn = new List<Candidate>();

            IList<IVertex> toUseVertexList = null;

            switch (type)
            {
                case SpecialKeywordType.EmptyKeyword:
                    toUseVertexList = possible_emptyKeyword;
                    break;

                case SpecialKeywordType.NewVertexKeyword:
                    toUseVertexList = possible_newVertexKeyword;
                    break;

                case SpecialKeywordType.LinkKeyword:
                    toUseVertexList = possible_linkKeyword;
                    string rawLinkKeyword = value == null ? "" : value.ToString();
                    string normalizedLinkKeyword = ZeroCodeCommon.stringFromLinkKeywordString(dict, rawLinkKeyword);
                    value = new ToVertexMock(normalizedLinkKeyword, null);
                    break;
            }

            if (toUseVertexList == null)
                return ktdListToReturn;

            foreach (IVertex keywordVertex in toUseVertexList)
            {
                Candidate candidate = new Candidate(dict.Patterns[keywordVertex], this);

                candidate.matchedOnPositionInText = matchedOnPositionInText;

                List<object> l = new List<object>();
                l.Add(value);

                candidate.parameters.Add("value", l);

                ktdListToReturn.Add(candidate);
            }

            return ktdListToReturn;
        }

        // Parent identity affects matching only through its multiline rule. Recursion
        // depth matters only when the child starts at its parent's position.
        private readonly record struct MatchKey(int Start, int Depth, int End, int AtomEnd,
            bool Stop, bool HasSuffix, bool Top, bool Local, bool MultilineParent, string Filter,
            bool Space, int Line, int LastLine, int ParentTabs);
        private readonly record struct MatchResult(List<Candidate> examinedKeywords, string link, int newPos);
        private Dictionary<MatchKey, MatchResult> memo = new();
        private Dictionary<string, (int From, int Match)> suffixSearches = new(StringComparer.Ordinal);

        private int LiteralEnd(string source, int start, int limit)
        {
            for (int i = start + 1; i < limit; i++)
            {
                if (source[i] == dict.EscapeCharacter) i++;
                else if (source[i] == dict.NewVertexSuffix) return i + 1;
            }
            return -1;
        }

        // Alternatives often ask for the same delimiter at successively later
        // positions. Remember the entire interval with no match, including EOF.
        private int FindSuffix(string suffix, int start)
        {
            if (suffixSearches.TryGetValue(suffix, out var cached) && start >= cached.From &&
                (cached.Match < 0 || start <= cached.Match))
                return cached.Match;
            int position = text.IndexOf(suffix, start, StringComparison.Ordinal);
            suffixSearches[suffix] = (start, position);
            return position;
        }

        void MatchKeyword(ParsingStack s,
            int startPos,
            int previousStart,
            int parentDepth,
            int endPos,
            int atomEnd,
            bool canStopByForAtomParts,
            bool afterKeywordPartExist,
            out List<Candidate> examinedKeywords,
            out string link,
            bool isTopLevelCall,
            ref int newPos,
            bool lookForLocalRootOnly,
            IVertex parentKeyword,
            string keywordsFilter,
            bool isSpaceNext)
        {
            bool sameStart = !isTopLevelCall && startPos == previousStart;
            int sameStartDepth = sameStart ? parentDepth + 1 : 0;
            var memoKey = new MatchKey(startPos, sameStartDepth, endPos, atomEnd,
                canStopByForAtomParts, afterKeywordPartExist, isTopLevelCall, lookForLocalRootOnly,
                parentKeyword != null && dict.Info[parentKeyword].hasCRLF, keywordsFilter,
                isSpaceNext, s.lineNo, s.endLine, s.memory_tabCount);
            if (memo.TryGetValue(memoKey, out var cachedMatch))
            {
                if (Metrics != null) Metrics.MemoHits++;
                examinedKeywords = cachedMatch.examinedKeywords;
                link = cachedMatch.link;
                newPos = cachedMatch.newPos;

                if (examinedKeywords != null && examinedKeywords.Count > 0)
                    MoveParsingStackForwardToConsumedPosition(s, newPos);

                return;
            }

            examinedKeywords = new List<Candidate>();

            link = null;

            bool lineEnd = s.currentLineInfo.IsLineEnd(startPos);
            if (lineEnd || startPos == atomEnd || startPos >= endPos)
            {
                if (lineEnd) newPos = s.currentLineInfo.lineEnd_NoTrim + 1;
                memo.TryAdd(memoKey, new MatchResult(examinedKeywords, link, newPos));
                return;
            }
            int sPos = startPos;
            bool shallProceed = true;

            int tryNewPos = 0;
            string tryLink = null;
            string trySpecialKeyword = null;
            int savedLine = -1;

            SpecialKeywordType specialType = SpecialKeywordType.NewVertexKeyword; // got to intialize

            IList<IVertex> emptyPatterns = null;
            IList<IVertex> valuePatterns = null;
            IList<IVertex> linkPatterns = null;

            int atomPosition;

            bool _isLink = ZeroCodeCommon.isLinkString(dict, text, sPos);

            if (!ZeroCodeCommon.testIfIsKeywordSubstring(sPos, text, dict.allKeywordsSubstringsDictionary, null) || _isLink)
            {
                if (!isTopLevelCall && _isLink) // @
                {
                    tryLink = ZeroCodeCommon.tryStringFromLinkString(dict, text, sPos, ref sPos, atomEnd,
                        dict.allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts);

                    atomPosition = sPos;
                }
                else
                {
                    if (text[startPos] == dict.NewVertexPrefix)
                    {
                        sPos = LiteralEnd(text, startPos, s.currentLineInfo.lineEnd + 1);
                        if (sPos < 0)
                        {
                            s.currentLineInfo.InvalidLiteral = true;
                            return;
                        }
                        trySpecialKeyword = ZeroCodeCommon.stringFromNewVertexString(dict, text[startPos..sPos]);
                        specialType = SpecialKeywordType.NewVertexKeyword;

                        atomPosition = sPos;

                        sPos++;
                    }
                    else
                    {
                        string foundString;
                        bool isLinkKeyword = false;

                        foundString = ZeroCodeCommon.tryEscapedLinkStringAndDeescape(dict, text, ref sPos);
                        if (foundString == null && sPos != startPos)
                        {
                            // An unterminated quoted identifier leaves the shared
                            // scanner at the newline. Never scan into the next line.
                            s.currentLineInfo.InvalidLiteral = true;
                            return;
                        }

                        if (foundString != null)
                        {
                            atomPosition = sPos;
                        }
                        else
                        {
                            isLinkKeyword = ZeroCodeCommon.isLinkKeywordString(dict, text, sPos);

                            bool isInEscape = false;

                            while (shallProceed)
                            {
                                sPos++;

                                if (isLinkKeyword)
                                {
                                    if (isInEscape == false && text[sPos] == dict.EscapedSequencePrefix)
                                    {
                                        isInEscape = true;
                                    }
                                    else if (isInEscape && text[sPos] == dict.EscapedSequenceSuffix)
                                        isInEscape = false;
                                }

                                if (!isLinkKeyword && ZeroCodeCommon.testIfIsKeywordSubstring(sPos, text, dict.allKeywordsSubstringsDictionary_witchoutAlpha, null))
                                    shallProceed = false;

                                if (isLinkKeyword && !isInEscape && ZeroCodeCommon.testIfIsKeywordSubstring(sPos, text, dict.allKeywordsSubstringsPositiveDictionary_witchoutLinkKeywordParts, dict.allKeywordsSubstringsNegativeDictionary_witchoutLinkKeywordParts))
                                    shallProceed = false;

                                if (s.currentLineInfo.IsLineEnd(sPos))
                                {
                                    sPos = s.currentLineInfo.lineEnd + 1; // now should be corrected

                                    shallProceed = false;
                                }

                                if (sPos == atomEnd)
                                    shallProceed = false;
                            }

                            atomPosition = sPos;

                            foundString = text.Substring(startPos, sPos - startPos);
                        }

                        trySpecialKeyword = foundString;

                        if (isLinkKeyword)
                            specialType = SpecialKeywordType.LinkKeyword;
                        else
                            specialType = SpecialKeywordType.EmptyKeyword;

                        sPos++;
                    }
                }

                bool stopAtAtom = afterKeywordPartExist
                    ? atomPosition == atomEnd && sameStartDepth > 2
                    : sPos == atomEnd || sameStart;
                dict.emptyKeywordByGroups.TryGetValue(keywordsFilter, out emptyPatterns);
                dict.newVertexKeywordByGroups.TryGetValue(keywordsFilter, out valuePatterns);
                dict.linkKeywordByGroupsDictionary.TryGetValue(keywordsFilter, out linkPatterns);
                if (tryLink != null || (stopAtAtom && keywordsFilter.Length != 0))
                {
                    link = tryLink;

                    newPos = sPos;

                    if (trySpecialKeyword != null)
                    {
                        IList<Candidate> ktdList = CreateSpecialKeyword(s, trySpecialKeyword, sPos - 1, specialType, valuePatterns, emptyPatterns, linkPatterns);

                        Candidate maxKtd = null;
                        int maxKtdNewPos = -1;

                        foreach (Candidate candidate in ktdList)
                        {
                            newPos = MatchLocalRoot(s, newPos, sPos, candidate, isSpaceNext);

                            if (maxKtd == null || newPos > maxKtdNewPos)
                            {
                                maxKtd = candidate;
                                maxKtdNewPos = newPos;
                            }
                        }

                        if (maxKtd != null)
                            examinedKeywords.Add(maxKtd);
                    }

                    cachedMatch = new MatchResult(examinedKeywords, link, newPos);

                    memo.TryAdd(memoKey, cachedMatch);

                    return;
                }
                else
                {
                    tryNewPos = sPos;

                    sPos = startPos;

                    if (trySpecialKeyword != null)
                    {
                        savedLine = s.lineNo - 1;
                    }
                }
            }

            // Bound left recursion at one level for unfiltered patterns and two for named groups.
            if (keywordsFilter == "Atom" || sameStartDepth > (keywordsFilter.Length == 0 ? 1 : 2))
            {
                memo.TryAdd(memoKey, new MatchResult(examinedKeywords, link, newPos));
                return;
            }
            var patterns = dict.Candidates(keywordsFilter, lookForLocalRootOnly, text[sPos]);
            if (Metrics != null) Metrics.Attempts += patterns.Length;
            foreach (var pattern in patterns)
                examinedKeywords.Add(new Candidate(pattern, this));

            var spare = new List<Candidate>(examinedKeywords.Count);
            Dictionary<(string Filter, string Suffix, bool Stop, bool Multiline), (object Parameter, int Until)> parameterCache = null;
            shallProceed = true;
            while (shallProceed)
            {
                var newExaminedKeywords = spare;
                newExaminedKeywords.Clear();
                foreach (Candidate candidate in examinedKeywords)
                {
                    if (candidate.state == MatchState.Matched ||
                        (candidate.state == MatchState.Waiting && sPos < candidate.waitingUntilPositionInText))
                    {
                        newExaminedKeywords.Add(candidate);
                        continue;
                    }
                    if (candidate.currentPositionInKeyword == candidate.keyword.Length)
                    {
                        candidate.state = MatchState.Matched;
                        candidate.matchedOnPositionInText = sPos;
                        newExaminedKeywords.Add(candidate);
                        continue;
                    }
                    if (candidate.state == MatchState.Waiting && sPos != candidate.waitingUntilPositionInText)
                    {
                        newExaminedKeywords.Add(candidate);
                        continue;
                    }
                    candidate.state = MatchState.Literal;
                    if (candidate.AtParameter(s, sPos))
                        candidate.BeginParameter(sPos);
                    else if (candidate.MatchesCharacter(s, sPos) &&
                        (candidate.keyword[0] != dict.CodeGraphLinkPrefix ||
                         (sPos + 1 < text.Length && text[sPos + 1] == dict.CodeGraphLinkPrefix)))
                    {
                        candidate.Advance(sPos);
                        newExaminedKeywords.Add(candidate);
                    }
                }

                parameterCache?.Clear();
                // check if anything fits info keyword parameters
                foreach (Candidate candidate in examinedKeywords)
                    if (candidate.state == MatchState.Parameter)
                    {
                        if (Metrics != null) Metrics.ParameterCalls++;
                        int beforeParameter = sPos;

                        while (text[sPos] == ' ') // spaces handling
                            sPos++;

                        bool cacheHit = false;

                        object foundParameter = null;

                        string paramFilterName = candidate.ParameterFilter;
                        var info = dict.Info[candidate.keywordVertex];
                        var key = (paramFilterName, candidate.afterParameterString, info.NonSelfRecursiveParameters, info.hasCRLF);
                        if (parameterCache != null && parameterCache.TryGetValue(key, out var cached))
                        {
                            cacheHit = true;
                            foundParameter = cached.Parameter;
                            candidate.waitingUntilPositionInText = cached.Until;
                        }
                        if (!cacheHit)
                        {
                            int parameterEnd = atomEnd;

                            bool hasSuffix = false;

                            bool spaceAfter = false;

                            if (candidate.afterParameterString != "")
                            {
                                if (candidate.afterParameterString.Length > 0 && candidate.afterParameterString[0] == ' ')
                                    spaceAfter = true;

                                int sPosAfterParameter = FindSuffix(candidate.afterParameterString, sPos);

                                if (sPosAfterParameter != -1
                                    && ((sPosAfterParameter < endPos) || (endPos == 0)))
                                {
                                    parameterEnd = sPosAfterParameter;
                                    hasSuffix = true;
                                }
                                else
                                    parameterEnd = -1; // do not search; this keyword does not fit in text
                            }

                            if (parameterEnd != -1)
                            {
                                List<Candidate> foundKeywords = null;
                                string foundLink = null;
                                int _newPos = 0;

                                var child = new ParsingStack(s) { can_initialize_memory_tabCount = true };
                                MatchKeyword(child, sPos, startPos, sameStartDepth,
                                    endPos, parameterEnd, info.NonSelfRecursiveParameters,
                                    hasSuffix, out foundKeywords, out foundLink, false, ref _newPos,
                                    false, candidate.keywordVertex, paramFilterName, spaceAfter);

                                if (foundLink != null)
                                {
                                    candidate.waitingUntilPositionInText = _newPos;

                                    foundParameter = new ToVertexMock(foundLink, null);
                                }

                                if (foundKeywords.Count > 0)
                                {
                                    candidate.waitingUntilPositionInText = _newPos - 1;

                                    foundParameter = foundKeywords[0];
                                }
                            }
                        }

                        if (foundParameter != null)
                        {
                            if (!cacheHit)
                                (parameterCache ??= new())[key] = (foundParameter, candidate.waitingUntilPositionInText);
                            candidate.AddParameter(candidate.currentlyProcessedParameterName, foundParameter);

                            newExaminedKeywords.Add(candidate);
                        }
                        else
                            sPos = beforeParameter;

                        candidate.state = MatchState.Waiting;
                    }

                spare = examinedKeywords;
                examinedKeywords = newExaminedKeywords;

                int matchedKeywords = 0;
                int nextActive = Math.Min(endPos, s.currentLineInfo.lineEnd);
                if (canStopByForAtomParts) nextActive = Math.Min(nextActive, atomEnd);
                foreach (Candidate candidate in examinedKeywords)
                {
                    if (candidate.state == MatchState.Matched)
                        matchedKeywords++;
                    else if (candidate.state == MatchState.Waiting && candidate.waitingUntilPositionInText > sPos)
                        nextActive = Math.Min(nextActive, candidate.waitingUntilPositionInText);
                    else
                        nextActive = sPos;
                }

                // No literal can consume a character in this interval. Still visit
                // the last character of the line for SUB and continuation checks.
                if (matchedKeywords < examinedKeywords.Count && nextActive > sPos + 1)
                    sPos = nextActive - 1;

                if (matchedKeywords == examinedKeywords.Count && matchedKeywords >= 1)
                {
                    shallProceed = false;
                }

                if (canStopByForAtomParts && sPos == atomEnd)
                {
                    shallProceed = false; // end of this part of text
                }

                if (sPos == endPos)
                {
                    shallProceed = false; // end of this part of text
                }

                if (shallProceed)
                {
                    sPos = SubAndChildCheckAndProcess(s, endPos, examinedKeywords, null, sPos, parentKeyword);

                    if (s.currentLineInfo.IsLineEnd(sPos)) // NEW LINE

                    {
                        sPos = s.currentLineInfo.lineEnd_NoTrim + 1;

                        bool anyKeywordMatched = false;
                        bool anyKeywordContinuesOnNextLine = false;

                        foreach (Candidate candidate in examinedKeywords)
                        {
                            if (candidate.state == MatchState.Matched)
                                anyKeywordMatched = true;

                            if (candidate.NextPatternCharacterIsNewline())
                                anyKeywordContinuesOnNextLine = true;
                        }

                        // A finished single-line keyword must not abandon a block that still owes \r\n}.
                        // Only local-root walks (the block itself) keep going; a top-level line stays the keyword that already matched.
                        if (anyKeywordMatched && !(lookForLocalRootOnly && anyKeywordContinuesOnNextLine))
                        {
                            shallProceed = false; // end of line and one of keywords matched
                        }

                        if (shallProceed) // jump to next line
                        {
                            if (s.can_initialize_memory_tabCount)
                            {
                                s.memory_tabCount = s.currentLineInfo.tabCount;
                                s.can_initialize_memory_tabCount = false;
                            }

                            sPos++;

                            newExaminedKeywords = spare;
                            spare = examinedKeywords;
                            newExaminedKeywords.Clear();

                            foreach (Candidate candidate in examinedKeywords)
                            {
                                if (candidate.state == MatchState.Matched)
                                {
                                    newExaminedKeywords.Add(candidate);
                                    continue;
                                }

                                if (candidate.state == MatchState.Literal &&
                                    candidate.MatchesCharacter(s, sPos))
                                {
                                    candidate.Advance(sPos);

                                    newExaminedKeywords.Add(candidate);
                                }

                                if (candidate.state == MatchState.Waiting &&
                                    sPos <= candidate.waitingUntilPositionInText)
                                    newExaminedKeywords.Add(candidate);
                            }

                            examinedKeywords = newExaminedKeywords;

                            shallProceed = s.ParseNextLine();

                            if (shallProceed)
                                sPos = s.currentLineInfo.PositionAfterParentTabs(s) - 1;
                        }
                    }

                    if (examinedKeywords.Count == 0)
                    {
                        shallProceed = false; // no keyword found
                    }
                }

                sPos++;

                if (s.currentLineInfo.IsLineEnd(sPos))
                    sPos = s.currentLineInfo.lineEnd_NoTrim + 1;
            }

            s.memory_tabCount = -1;
            s.can_initialize_memory_tabCount = true;

            if (examinedKeywords.Count > 0)
            {
                int longest = -1;
                foreach (var candidate in examinedKeywords)
                    if (candidate.state == MatchState.Matched)
                        longest = Math.Max(longest, candidate.matchedOnPositionInText);
                Candidate maxKtd = null;
                int maxKtdSpos = -1;
                int savedSpos = sPos;
                foreach (var candidate in examinedKeywords)
                {
                    if (candidate.state != MatchState.Matched || candidate.matchedOnPositionInText != longest) continue;
                    int consumed = longest <= s.currentLineInfo.lineEnd
                        ? MatchLocalRoot(s, savedSpos, longest + 1, candidate, isSpaceNext) : savedSpos;
                    if (maxKtd == null || consumed > maxKtdSpos)
                    {
                        maxKtd = candidate;
                        maxKtdSpos = consumed;
                    }
                }
                examinedKeywords.Clear();
                if (maxKtd != null)
                {
                    sPos = maxKtdSpos;
                    examinedKeywords.Add(maxKtd);
                }
            }

            // if no keywords found, we can use tryNewVertex/tryLink, that are:
            // - filling needed space
            // - endPos==0 => needed space not defined

            if (examinedKeywords.Count == 0)
            {
                link = tryLink;

                newPos = tryNewPos;

                if (trySpecialKeyword != null)
                {
                    IList<Candidate> ktdList = CreateSpecialKeyword(s, trySpecialKeyword, tryNewPos - 1, specialType, valuePatterns, emptyPatterns, linkPatterns);

                    Candidate maxKtd = null;
                    int maxKtdNewPos = -1;

                    if (ktdList.Count > 0)
                    {
                        s.lineNo = savedLine;
                        s.ParseNextLine();
                    }

                    foreach (Candidate candidate in ktdList)
                    {
                        int _newPos = SubAndChildCheckAndProcess(s, endPos, null, candidate, newPos - 2, parentKeyword);

                        if (_newPos > newPos - 2)
                            newPos = _newPos + 2;

                        newPos = MatchLocalRoot(s, newPos, newPos, candidate, isSpaceNext);

                        if (maxKtd == null || newPos > maxKtdNewPos)
                        {
                            maxKtd = candidate;
                            maxKtdNewPos = newPos;
                        }
                    }

                    if (maxKtd != null)
                        examinedKeywords.Add(maxKtd);
                }
            }
            else
                newPos = sPos;

            cachedMatch = new MatchResult(examinedKeywords, link, newPos);

            memo.TryAdd(memoKey, cachedMatch);
        }
        private int SubAndChildCheckAndProcess(ParsingStack s, int endPos, List<Candidate> examinedKeywords, Candidate _ktd, int sPos, IVertex parentKeyword)
        {
            int outPos = CheckIfThereIsSubTextAndProcessIt(s, endPos, examinedKeywords, _ktd, sPos);

            if (outPos == sPos)
                return CheckIfInsideKeywordAndIfThereIsChildTextAndProcessIt(s, endPos, examinedKeywords, _ktd, sPos, parentKeyword);
            else
                return outPos;
        }

        private int CheckIfThereIsSubTextAndProcessIt(ParsingStack s, int endPos, List<Candidate> examinedKeywords, Candidate _ktd, int sPos)
        {
            if (examinedKeywords == null)
            {
                examinedKeywords = new List<Candidate>();
                examinedKeywords.Add(_ktd);
            }

            if (sPos + 1 < endPos && s.currentLineInfo.IsLineEnd(sPos + 1)) // SUB TEXT

            {
                int nextLineWithSameTabCount = s.NextLineAtSameIndent();

                if (nextLineWithSameTabCount != -1 && nextLineWithSameTabCount <= s.endLine &&
                    lineInfoList[nextLineWithSameTabCount].startsWithLineContinuation)
                {
                    foreach (Candidate candidate in examinedKeywords)
                    {
                        TextRange subText = new TextRange();
                        subText.begLine = s.lineNo + 1;
                        subText.endLine = nextLineWithSameTabCount - 1;

                        bool canAddRange = true;

                        foreach (KeyValuePair<object, TextRange> kvp in s.subTextRanges)
                            if (kvp.Key is Candidate)
                                if (kvp.Value.begLine == subText.begLine && ContainsCandidate(candidate, (Candidate)kvp.Key))
                                    canAddRange = false;

                        if (subText.begLine > subText.endLine)
                            canAddRange = false;

                        if (canAddRange)
                            if (candidate.lastAddedParameter == null || candidate.isCurrentlyProcessedSubParameter)
                            {
                                s.subTextRanges.TryAdd(candidate, subText);
                            }
                            else
                                if (!s.subTextRanges.ContainsKey(candidate.lastAddedParameter))
                                {
                                    s.subTextRanges.Add(candidate.lastAddedParameter, subText);
                                }
                    }

                    s.GoToLine(nextLineWithSameTabCount);

                    foreach (Candidate candidate in examinedKeywords)
                        if (candidate.state == MatchState.Waiting && candidate.waitingUntilPositionInText == sPos + 1)
                            candidate.state = MatchState.Literal;

                    sPos = s.currentLineInfo.lineBeg;
                }
            }

            return sPos;
        }

        private int CheckIfInsideKeywordAndIfThereIsChildTextAndProcessIt(ParsingStack s, int endPos, List<Candidate> examinedKeywords, Candidate _ktd, int sPos, IVertex parentKeyword)
        {
            if (parentKeyword == null || !dict.Info[parentKeyword].hasCRLF)
                return sPos;

            int lineBeg = lineInfoList[s.lineNo].lineBeg;
            int lineEnd = lineInfoList[s.lineNo].lineEnd;
            if (sPos + 1 >= endPos || !s.currentLineInfo.IsLineEnd(sPos + 1)) return sPos;
            string lineText = "";

            if (lineBeg >= 0 && lineEnd >= lineBeg && lineEnd < text.Length)
                lineText = text.Substring(lineBeg, lineEnd - lineBeg + 1);

            if (LineContainsUnescapedCrlfOperator(lineText, dict.CRLFoperator))
                return sPos;

            if (examinedKeywords == null)
            {
                examinedKeywords = new List<Candidate>();
                examinedKeywords.Add(_ktd);
            }

            if (sPos + 1 < endPos && s.currentLineInfo.IsLineEnd(sPos + 1))
            {
                int nextLineLessTabCount = s.EndOfNestedBlock();

                if (nextLineLessTabCount > s.lineNo + 1 && nextLineLessTabCount - 1 <= s.endLine &&
                    !lineInfoList[nextLineLessTabCount].startsWithLineContinuation)
                {
                    bool rangeAdded = false;

                    foreach (Candidate candidate in examinedKeywords)
                        if (!dict.Info[candidate.keywordVertex].hasCRLF)
                        {
                            TextRange subText = new TextRange();
                            subText.begLine = s.lineNo + 1;
                            subText.endLine = nextLineLessTabCount - 1;

                            bool canAddRange = true;

                            foreach (KeyValuePair<object, TextRange> kvp in s.subTextRanges)
                                if (kvp.Key is Candidate)
                                    if (kvp.Value.begLine == subText.begLine && ContainsCandidate(candidate, (Candidate)kvp.Key))
                                        canAddRange = false;

                            if (subText.begLine > subText.endLine)
                                canAddRange = false;

                            if (canAddRange)
                            {
                                rangeAdded = true;
                                s.subTextRanges.TryAdd(candidate, subText);
                            }
                        }

                    if (rangeAdded)
                    {
                        s.GoToLine(nextLineLessTabCount - 1);

                        sPos = s.currentLineInfo.lineEnd;
                    }
                }
            }

            return sPos;
        }

        bool ContainsCandidate(Candidate test, Candidate child)
        {
            if (test == child)
                return true;

            foreach (List<object> l in test.parameters.Values)
                foreach (object o in l)
                    if (o is Candidate)
                        if (ContainsCandidate((Candidate)o, child))
                            return true;

            return false;
        }

        private int MatchLocalRoot(ParsingStack s, int newPos, int sPos, Candidate candidate, bool isSpaceNext)
        {
            KeywordInfo ki = dict.Info[candidate.keywordVertex];
            if (!ki.HasLocalRoot || sPos <= 0)
                return newPos;

            // A space required by the outer pattern belongs to that pattern.
            if (!isSpaceNext)
                while (sPos <= text.Length && text[sPos - 1] == ' ')
                    sPos++;
            if (sPos >= text.Length) return newPos;

            int consumed = 0;
            MatchKeyword(s, sPos - 1, -1, 0, text.Length - 1, text.Length - 1, false, false,
                out var matches, out _, true, ref consumed, true, null, ki.LocalRootKeywordsGroup ?? "", isSpaceNext);
            if (matches.Count == 0) return newPos;
            candidate.LocalRootNext = matches[0];
            return consumed;
        }
    }
}
