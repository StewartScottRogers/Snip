# ADR-0508: snip data waits for no thread of the pool while a command runs

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-985)
- **Changes:** where the watch over a command's input of ADR-0359 and ADR-0461 runs, and how `system` and `exec` read a program's standard error

## Context

On a Windows runner of four processors a `tee -p` to a command that had gone took 24 s, while 200 runs of the same process waited for programs that `system`
had started. Measured on Windows with `DOTNET_PROCESSOR_COUNT=4`: a write to the gone command took 20.6 s, and the timer that was to fire after 1 s fired
after 20.6 s, with the thread pool standing at 21 threads.

- `system` and `exec` on Windows read the program's standard error with `ReadToEndAsync`. The pipe of `Process` cannot be read without a thread waiting, so
  each program held a thread of the pool for as long as it ran.
- `CommandInput`'s timer came from `TimeProvider.System`, whose callbacks run on the pool. Until a thread was free or added, nobody closed snip's copy of the
  end the command reads from, and the write waited.

## Decision

- The timer of `CommandInput` runs its callback on a thread of its own (`OwnThreadTimerClock`). Such a thread sleeps until the earliest time it was last set
  to, so setting and unsetting the watch at every write wakes it at most about once a second.
- `system` and `exec` read standard error on a thread of their own.

Both are needed. The second stops snip from taking the pool's threads. The first also covers threads that the caller of the .NET API holds, for example when
it calls `RunAsync` on the pool: `RunAsync` is synchronous, so a `system` of such a run holds that thread.

## Alternatives

- **Only the second.** A server that calls snip on the pool would still delay `tee -p` by as long as its other programs run.
- **More threads for the pool** (`ThreadPool.SetMinThreads`). It changes a setting of the caller's whole process.

## Consequences

- A run that fills a command's input has one more thread, and each `system` and `exec` on Windows one more, until it ends.
- A run that is cancelled stops the command of a `tee -p` from a work item of the pool, as before (ADR-0381).
