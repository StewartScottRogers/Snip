# ADR-0412: jq's generators await their sources, so recursion of any shape runs on the heap

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-302)
- Amends ADR-0143 (its sources ran on drivers nested on the thread's stack) and ADR-0199 (how an error reaches a source)

## Context

ADR-0143 took tail calls and pushed generators off the thread's stack, but a node that consumes a sub-generator's
outputs (an operand, `[f]`, the left of a pipe, `reduce`, a path) still ran it on a driver of its own from inside its
own step. Each level of such recursion nested on the thread's stack: about 1,000 levels on .NET's default stack. The
overflow cannot be caught and ends the process, also that of a host of the .NET API. jq-1.8.2 recurses a million levels.

Measured on 2026-12-24 with the pinned jq: `def f: if . == 0 then 0 else (. - 1 | f) + 1 end; N | f` runs at
N = 12,000,000 and fails at 16,000,000. Endless recursion (`def f: 1 + f; f`) ends when jq's stack cannot grow past about
1.2 GB (Linux, in a container of 4 GB) or 1.8 GB (Windows, in a job of 3 GB), whatever memory is left: it writes
`jq: error: cannot allocate memory` and aborts, which `try` does not catch. The exit code is 134 on Linux and
0xC0000409 on Windows.

## Decision

1. **A generator awaits a source.** `JqStep<T>.Await(driver)` asks for the next result of a source, which still has a
   driver of its own. The generator's `Next` runs again once the driver holds that result. No generator runs a driver itself.
2. **`JqDriverStack` runs the drivers** in one loop, over one stack on the heap: an awaited driver goes on top, and the one
   beneath goes on when it has a result. An error that no generator of a driver recovers is raised in the generator that
   awaits it. The order of evaluation is that of ADR-0143, so laziness, `input`, `debug` and the state of `reduce` keep
   theirs.
3. **Errors are offered in a loop too.** `JqGenerator<T>.Source(index)` names a generator's sources in the order ADR-0199
   offers them an error, and `ResumeAt` says which recovered. A `break` is a step (`Raise`), not an exception.
4. **Nodes that ran a filter to its end are generators**: `JqDrainedOutputs` (`[f]`, `last(f)`, `debug(f)`, `reduce`, `a = b`)
   and `JqFirstOutputs` (the update of `a |= f`). `..` keeps its place in a value on a heap stack as well.
5. **An evaluation holds at most 5,000,000 generators at once** (`JqRunContext.GeneratorLimit`). One more raises
   `JqStackExhausted`, which is no jq error, so `try` does not catch it; `snip json` writes jq's message and exits with the code of jq's
   abort on that platform. The endless programs measured, one for each of ten shapes, stop there with 0.9 to 1.8 GB in use,
   about what jq uses. The count is of generators, not bytes: a program that keeps large values at every level uses more,
   as in jq. `snip-mcp` limits the memory of each call besides (ADR-0353).

## Consequences

- No recursion of a jq program is bounded by the thread's stack. The limit allows 2,500,000 levels of `(. - 1 | f) + 1`,
  5,000,000 of `[f]`, and fewer where a level holds more generators: `flatten` of an array nested a million deep, which jq
  manages, stops at the limit.
- What still recurses on the thread's stack follows the depth of a value or of the program's text, not of its recursion:
  comparing and sorting values, `contains`, and reading a node nested in the source. jq refuses to compare values nested more than 10,000
  deep; snip does not yet, and ends the process at some millions (BL-948). `JqDeepStackRunner`'s 256 MiB stack stays for these.
- Output written before the limit stays written, where jq's abort loses what it had buffered.
- Ordinary programs cost about the same. Least processor time of five runs before and after, native build: a `reduce` over a million numbers
  0.77 and 0.95 s; 300,000 objects built, filtered and added 2.41 and 2.70 s; `map` and `sort_by` of 200,000 numbers 1.06 and 1.08 s; 100,000
  `+=` updates 2.09 and 1.92 s; `first` 100,000 times 0.95 and 0.91 s; 100,000 `?//` bindings 0.86 and 0.89 s; 800,000 sums of combinations
  1.17 and 1.27 s. The slowest case, up to a quarter more, is a loop that does almost nothing for each output it awaits. A driver
  whose source is one known output has it at once, without being run, which won back about half of the first version's extra time.
  A million levels of `(. - 1 | f) + 1` take about 840 MB, where jq takes 150 MB.
