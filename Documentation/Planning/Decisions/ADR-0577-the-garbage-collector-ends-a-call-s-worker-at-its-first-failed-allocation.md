# ADR-0577 — The garbage collector ends a call's worker at its first failed allocation

- **Status:** Accepted; amends ADR-0353; amended by ADR-0580
- **Date:** 2026-12-28
- **Decided by:** Claude under Stewart's delegation (BL-1010)

## Context

ADR-0353 ends a worker at its first failed allocation, from a handler of first chance exceptions. The runtime allocates before it
calls that handler: the `OutOfMemoryException` object and the handler's event arguments. At the heap limit those allocations fail too,
each after a full compacting collection, and a worker could go round like that for minutes or for ever without reaching the handler.
Its call was not answered. It used processor time, so ADR-0459 did not end it.

Measured with four processors and four copies of the calls of `SnipMcp_OrdinaryCallsBesideOnesThatHoldTooMuch_AnswerInFull` beside
each other. Linux: 3 hangs in about 1,800 runs, also with the server of 0.1.0-preview.5; stacks of a hung worker showed two threads at
full collections, one of them inside the dispatch of the `OutOfMemoryException`. Windows: 22 of 1,000 runs had a call unanswered after
60 s; some were answered within the next 120 s. One run alone did not hang in 150 on Linux.

## Decision

- **The server starts each worker with `DOTNET_GCBreakOnOOM=1`**, a setting of the runtime's collector: it makes a breakpoint as soon
  as an allocation cannot be made, before any managed code.
- **The worker has that breakpoint end it at once, writing nothing.** On Windows nothing handles it, so the process ends with the
  breakpoint's status, 0x80000003; the worker turns error reporting off first. Elsewhere the worker gives `SIGTRAP` the operating
  system's `_exit` itself as its handler, so the exit code is 5 and no core is dumped. The server reports both as it reports 86.
- The handler of first chance exceptions stays, for an `OutOfMemoryException` the collector did not cause.
- `$ENV` in jq shows the user's value of the variable, not the worker's, as with the other variables of a worker.

## Consequences

- A call that needs too much fails as soon as it does, and no managed code of the command or the runtime runs after it.
- `GCBreakOnOOM` is a diagnostic setting of the runtime, not a promised interface.
  `SnipMcp_WorkerWhoseCollectorBreaks_EndsAtTheBreakpointWithNoAnswer` runs a worker with it and fails if the worker does not end
  as said above.
