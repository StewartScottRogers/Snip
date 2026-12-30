# ADR-0588: SnipClient runs each command on a thread of its own

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1024)

## Context

`SnipClient.RunAsync` ran the whole command on the calling thread and returned a finished task, so calls under `Task.WhenAll` ran one after
another and a UI thread blocked (reported by Snippy). Commands are synchronous (`ISnipCommand.Run`), and some wait for other threads.

## Decision

1. **Each call has a new thread**, from `Task.Factory.StartNew` with `LongRunning`, not a thread of the pool: a command blocks its thread, and
   many blocked pool threads would starve the pool that commands such as `fuzzy` wait on.
2. **The arguments are copied** before the call returns. A cancelled run still ends with `OperationCanceledException` (ADR-0587).
3. **Calls run side by side without a lock.** What one run could change for another was looked for in the commands and shared libraries:
   - `data`'s colours, float format and error reasons, `SideEffectGate` and `UserSettingsGate` are `AsyncLocal`: a run takes its caller's and
     what it sets stays with it. `data` and `json` copy the environment variables for each run (ADR-0282).
   - Thread statics (parsedatetime's contexts, the SQL and DSL deep stacks, ripgrep's buffers) belong to the run's own threads.
   - Process-wide caches (compiled patterns, SQL functions, syntaxes) are concurrent, locked, lazy, or give the same value whoever fills them.
4. **What the process has once is the caller's to share**: the working folder, the environment, the terminal and the disk. `disk`'s interactive
   view changes the working folder, and it, interactive `fuzzy` and pagers take the terminal. Files two commands write are not coordinated, as
   with two `snip` processes. `RunAsync`'s documentation says so.

## Consequences

- A process that ends without awaiting a call ends the command with it, also one that is writing a file.
- A test that runs every command at once, and one that runs the MCP server's commands beside ones that may write, guard points 3 and 4.
- The MCP server does not use `SnipClient`: it runs each call in a process of its own.
