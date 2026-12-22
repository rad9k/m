using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace m0.ZeroCode
{
    // Optional per-invocation counters. Timed runs use a separate, uninstrumented session.
    internal sealed class Text2GraphParserMetrics
    {
        internal long RecognitionTicks;
        internal long RecognitionBytes;
        internal int Attempts;
        internal int ParameterCalls;
        internal int MemoHits;
        internal int Lines;
        internal long BuildTicks, LinksTicks, DeferredTicks, OrderTicks, ReplaceTicks;
        internal long LookupTicks, ImportTicks;
        internal int Lookups, Imports, ImportCacheHits, ReorderedEdges;

        internal long Begin() => Stopwatch.GetTimestamp();

        internal void Mark(ref long start, ref long phase)
        {
            long now = Stopwatch.GetTimestamp();
            phase += now - start;
            start = now;
        }
    }

    internal sealed partial class Text2GraphSessionFast
    {
        internal Text2GraphParserMetrics Metrics;

        private List<Candidate> RecognizeMeasuredLine(ParsingStack stack)
        {
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var matches = RecognizeLine(stack);
            Metrics.RecognitionTicks += Stopwatch.GetTimestamp() - start;
            Metrics.RecognitionBytes += GC.GetAllocatedBytesForCurrentThread() - bytes;
            Metrics.Lines++;
            return matches;
        }
    }
}
