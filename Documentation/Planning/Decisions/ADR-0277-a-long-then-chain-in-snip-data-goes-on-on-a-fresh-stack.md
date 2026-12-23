# ADR-0277: A long then chain in snip data goes on on a fresh stack

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-686)

## Context

`MillerChain` hands each record to the next verb inside the call of the one before it, so the call stack grows with the chain, for
a record from the input and for one that `tac` or `sort` emits at the end of the stream. A chain of 30,000 `cat` verbs ended snip
in a stack overflow, which .NET cannot catch, so it ended the API's or the MCP server's host too. mlr 6.24.0 runs each verb on a
goroutine of its own, and answers 100,000 verbs.

## Decision

- When the stack is nearly full, `MillerChain` gives the record to the next verb through `DslCallStack.Run` (ADR-0254): on a new
  thread with a 16 MB stack, while the caller waits.
- The chain and the DSL programs in it share ADR-0254's limit of two such stacks at once. Past them the run stops with
  `mlr: the then chain is too long.` and exit code 1. The text is snip's own: mlr has none.
- That error is a verb's failure like any other: output in flight is lost, and a `tee` or `split` before it still gets the rest
  of the batch (ADR-0255).

A queue for each verb was refused. It needs no stack, but `put`, `tee` and `print` would then write in another order, and
`head`, failures and end-of-stream contexts would need new rules. A fixed limit on the number of verbs was refused because the
stack a verb takes differs by verb, build and platform.

## Consequences

- The order of records and output is as before, since the calls are the same ones.
- Measured with the native build on Windows: 200,000 `cat` verbs and 30,000 `put` verbs answer as mlr does; 400,000 `cat` verbs
  end with the error. The managed build answers 100,000 `cat` verbs and ends 200,000 with it.
- Each record that crosses the end of a stack starts a thread. Only a chain of thousands of verbs does that.
- A chain of three verbs runs as fast as before; the task's Notes hold the measurements.
