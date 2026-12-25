# ADR-0381: A cancelled run ends with OperationCanceledException and leaves calls that wait behind

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-719)

## Context

No Miller project read `SnipInvocation.Cancellation`, so a .NET program that cancelled `SnipClient.RunAsync` for `data` waited until the run
ended, which for `bootstrap-ci -n 2000000000` is hours. The MCP server no longer has this problem: it ends the call's process (ADR-0353). In
the console Ctrl+C ends the process. So this is about a run inside the caller's own process, which nothing else can stop. mlr has nothing to
match. `snip json` needs the same (BL-820), so the way must suit a second port.

`find`, `search` and `disk` already look at the token and let `OperationCanceledException` out of `ISnipCommand.Run`.

A run can stay in two kinds of place: in work of its own, and in a call to the system that waits for someone else (a read from a pipe,
opening a named pipe, a write nobody reads, the end of a command). .NET cannot interrupt the second kind for every handle on every system.

## Decision

1. **A cancelled run throws `OperationCanceledException`, as the other ports do.** There is no exit code, and what was written to standard output
   is lost to an API caller. This also holds when the run fails because it was cancelled, or would have answered 0 just then.
2. **Work in memory looks at the token itself.** The token travels with what the work is given already. In Miller that is
   `IRecordSink.Cancellation`: the chain looks at every record it passes on, and a verb with long work between records looks at it there (each
   draw of a bootstrap, each comparison of a sort). Held output looks at each write.
3. **A call that may wait is made on a thread of the run's own and left behind** (`Snip.Cancellation`, `CancellableCalls.Call`). What may wait is a
   stream that cannot seek, a reader or writer of the caller's own, opening a file, and waiting for a program. A result that
   comes late is disposed. With a token that cannot be cancelled, as in the console, every call is made directly.
4. **Commands are stopped with what they started.** A cancelled run ends the process tree of `system`, `exec` and `--prepipe`, and that of
   `| command` and `tee -p` after half a second in which they may end by themselves. It starts no other.
5. **`-I` looks at the token just before it replaces a file**, so each file is either whole and old or whole and new.

## Consequences

- A port follows this by making one `CancellableCalls` per run and giving its token to the evaluator; `Shared/Cancellation` has the rules.
- A call that was left behind keeps its thread and its handle until the other end acts. That is the price of returning at all.
- Closing such a stream may wait as well: on Linux it waits for the read that was left behind (measured). A cancelled run waits half a second for it.
- A program that has left its parent's process tree is not stopped. That includes, on Windows with `MSYSTEM` set, what MSYS2's `sh` runs: MSYS2
  starts a program through a process that then goes, so .NET does not find it. `sh` itself is stopped.
- What `tee`, `split` and redirects had written to their files stays.
