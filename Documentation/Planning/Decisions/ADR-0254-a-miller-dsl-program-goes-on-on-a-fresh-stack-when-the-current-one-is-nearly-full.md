# ADR-0254 — A Miller DSL program goes on on a fresh stack when the current one is nearly full

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-660)

## Context

Every pass over a DSL program recurses: parsing, checking, warning, printing, compiling and evaluating. Go grows its stack up
to 1 GB; .NET ends the process when a thread's stack is full, and nothing can catch that. Through the API or the MCP server
it ends the host. Measured on Windows with 26 programs, each 5,000 levels, links or statements long:

- mlr 6.24.0 answers 25 and refuses one as a parse error. It answers 100,000 levels of parentheses, unary operators, `**`,
  `+`, ternaries, calls and `if` blocks too, in one to five seconds.
- snip crashed on 21 of them, the native build and the managed one alike, but for two that the managed one had not finished
  dying from after 60 seconds.
- A function that calls itself 40,000 times took mlr 41 seconds. One that never ends gave no answer in 550 seconds.

## Decision

- `DslCallStack.Run` wraps each recursive step. While .NET counts the stack as sufficient (about 128 KB free on a 64-bit
  system, in Native AOT too), the step is an ordinary call. Otherwise it runs on a new thread with a 16 MB stack while the
  caller waits, and its result or exception comes back to the caller. The test is of the stack that is left, so it holds
  whatever the thread's size: 256 KB in the tests, 512 KB on a macOS secondary thread, a thread-pool thread.
- A walk stands on at most two such stacks, 32 MB. Past them `DslNestingTooDeepException` stops the program with
  `mlr: the DSL program nests or recurses too deeply.` and exit code 1. The text is snip's own: mlr has none.
- Compiled code tests the stack at every 16th level of nesting and at each call of a function or subroutine, so a statement
  nested less deeply pays nothing.
- The parser climbs the binary operators' precedence in one frame instead of one for each of the 12 levels.

A depth limit alone was refused: one that is safe on 512 KB is far below the 5,000 levels mlr answers. Running everything on
one large thread was refused too: it only moves the crash, and it costs a thread for each record or a second one for the
stream. Rewriting the walks without recursion would have replaced the parser and the evaluator.

## Consequences

- All 26 programs give mlr's exit code and bytes at 5,000 levels. The native build answers 40,000 parentheses, unary
  operators and `+`, and ends 40,000 `if` blocks or nested calls with the error, where mlr answers. A function called itself
  30,000 times and was stopped at 60,000. The tests need less than one of the two stacks in a Debug build.
- A recursion without an end stops with the error in two to four seconds. With 256 MB of stacks it took 99 seconds, since each
  garbage collection reads the whole stack; that is why the limit is not nearer to Go's.
- Ordinary programs run as fast as before; the task's Notes hold the measurements.
- A program that keeps crossing the point where a stack is nearly full starts a thread each time. Only one already thousands
  of levels deep can.
- The built-in functions that walk a deeply nested value still recurse: BL-663.
