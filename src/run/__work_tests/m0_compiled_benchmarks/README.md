# Text2GraphProcessingCompiled: Release comparison

From `src/run` in PowerShell:

```powershell
dotnet build __work_tests/m0_compiled_benchmarks -c Release
& .\__work_tests\m0_compiled_benchmarks\Measure.ps1
```

Use `-Samples Query,SimpleTransformer -Launches 5` for a subset. The runner starts
a fresh process per sample and launch, alternating which parser goes first. It
uses the existing Fast benchmark inputs, including explicit edges for the two
desktop-only shorthands in the in-memory retail samples. The integration tests
also parse the original files on real TextStore roots, in both orders.

The timed section calls `Process` on a fresh destination, without the string
query cache. Fast's language index is already populated by bootstrap. We time
the compiled index, IL generation and explicit JIT preparation separately.
Production calls do not force JIT preparation. Each process records one first
parse per parser and the median of three warm calls (101 for the query). The
script reports medians across processes. `matchMs` is a **separate** instrumented
call, including conversion of the winning match to the graph emitter's input.
Do not subtract it from a different call's wall time.

## Initial measurements

Three launches per sample (.NET 10, Windows, Release). Times below are warm
`Process` medians in milliseconds, Fast followed by Compiled. Allocations are
managed bytes on the calling thread per parse, rounded to decimal MB or kB.

- `event:\Edge:{Meta:Scale}`: 2.300 → 1.939 ms; 60.6 → 47.7 kB; 3/3 wins.
- ChordProgressionGenerator: 26.16 → 19.23 ms; 2.74 → 1.23 MB; 3/3 wins.
- HarmonyMelodyTimeGenerator: 279.58 → 84.24 ms; 29.34 → 5.74 MB; 3/3 wins.
- SimpleTransformer: 506.77 → 168.62 ms; 50.93 → 8.38 MB; 3/3 wins.
- OnlineRetail: 2072.26 → 2064.02 ms; 168.33 → 47.21 MB; 2/3 wins.
- OnlineRetailDB: 135.51 → 126.58 ms; 8.47 → 8.89 MB; 2/3 wins.
- Synthetic: 816.53 → 319.75 ms; 70.76 → 12.26 MB; 3/3 wins.

Across the seven sample medians, index construction took 10–27 ms, emitting
the methods took 29–73 ms and explicit delegate preparation took 257–533 ms.
The estimated break-even is one initial call plus the positive first-call
deficit (including compilation and JIT) divided by the warm savings, rounded
up. With these inputs it was about 2093 uncached queries, 49 Chord calls, 2
Harmony calls, or 1 SimpleTransformer or Synthetic call. Do not rely on the
retail crossover: neither case won consistently. In particular, the separate
OnlineRetail recognition measurement fell from 396 to 55 ms without a clear
end-to-end win. These are not measurements of disk I/O or WPF rendering.

Keep the default parser unchanged. For an explicit trial construct
`Text2GraphProcessingCompiled(language)` and use the same `Process` arguments
as Fast. After editing a definition in place, call
`Text2GraphProcessingCompiled.Invalidate(language)` before the next parse.

## Graph build / link resolution pass (shared Fast + Compiled)

Phase profile (`dll profile OnlineRetail …`) showed OnlineRetail spending most of
the wall time in link/import lookup, and Synthetic in
`RestoreOutgoingEdgesToTextualOrder` recreating edges. Two shared-session changes:

1. Cache `ImportScope.Resolve` for the duration of a link/deferred pass even when
   the parse has scoped imports (previously the cache was disabled whenever any
   local import existed, so OnlineRetail re-resolved the same `@…` links ~1k times).
2. When restoring textual child order, permute same edge references in place with
   `MoveItemWithoutCallbacks` instead of delete/add recreation. Do **not** replace
   placeholders while preserving index inside `ResolveGraphLinks`: that changes
   sibling visitation order and dropped edges on OnlineRetail.

After those changes, a single-process Release warm run reported (Fast → IL ms):

- SimpleTransformer: 515 → 113; order phase ~1 ms (was tens of ms with recreates).
- OnlineRetail: 1286 → 971; import cache hits 1093 / 176 misses; order ~1 ms
  (was ~270–340 ms).
- OnlineRetailDB: 83 → 58.
- Synthetic: 354 → 121; order ~0.5 ms (was ~192–360 ms).

Numbers move a lot with machine load; treat them as directional. Remaining
OnlineRetail cost is still dominated by unique import/`Get` lookups and deferred
store links, not recognition. Use `profile` for phases and `Measure.ps1` for
multi-process medians.
