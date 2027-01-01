# ADR-0353 — Each MCP tool call runs in a process of its own, with a memory limit

- **Status:** Accepted; amended by ADR-0459 (a call that only waits is ended) ADR-0577 (how a process ends at its first failed allocation) and ADR-0580 (how macOS is given the limit)
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-818)

## Context

ADR-0348 bounds what a call writes, not what its command holds before it writes: `tac` in Miller, or an array in jq. The caller is not
trusted. The server must survive, answer the next call, and never give a wrong or cut answer that looks whole. Two designs were compared.

**A heap limit for the whole server** (`DOTNET_GCHeapHardLimit`). Measured with 512 MB and two hostile calls beside twelve ordinary ones:
the server lived, but an ordinary `snip_search` failed too, and half as many calls were answered in a minute as with the other design. The
exception can surface in any call, in the server's own code or in a static constructor, which then fails for ever. A command that
catches it can answer with less than it should. A stack overflow, which no code can catch, ends the server: two inputs did.

**A process for each call.** None of that can reach another call or the server. It costs a process start for each call.

## Decision

- **The server starts its own program once more for each call.** Any call can hold much, so there is no list of calls that need it. The
  call goes to the process's standard input; nothing from the client is on a command line. It is the only program the server starts, so
  ADR-0213 holds for what a caller can ask for: a call still only reads.
- **The next process is started ahead of its call**, so a call waits for a start only when calls come faster than that takes.
- **The process ends at its first failed allocation**, on any thread, before a handler sees the exception. So a command cannot catch it
  and answer. It ends through the operating system (`_exit`, `TerminateProcess`), found in advance, because `Environment.Exit` allocates.
- **An answer carries its length.** One that is not whole is an error, and none of it is returned.
- **All calls together get three quarters of the memory that is free** when a call comes while none is in progress, up to where the
  runtime calls the load high (90% of the computer or Linux container). Counting what the computer has instead let one call exhaust a
  2 GB job, where any process in it can die. A call gets 32 MB and half of what is left, at most 2 GB; up to half of the budget is kept as
  32 MB for each of the 16 calls. Below 32 MB a call is refused at once.
- **The limit is the runtime's heap limit**, set in the process by `GC.RefreshMemoryLimit` and not by a variable, which `$ENV` in jq would show.
  Background collections are off: with them, a process whose limit is set after its start locked up at a limit of some 100 MB in 6 of 8
  runs on Linux (native AOT) and 6 of 7 (installed runtime).
- **A worker's youngest generation is held to 16 MB, half of the smallest share** (BL-876). The runtime sizes it when the process starts,
  by the processor's cache, and does not fit it to a limit set later. So garbage alone could pass a small limit, and end a call that held
  almost nothing. The server sets `DOTNET_GCgen0size` and `DOTNET_GCgen0MaxBudget` for the worker in place of the user's; the second alone
  does not bound a size the user has set. The worker puts the user's values back before the command runs, so `$ENV` in jq shows those.
- **Each call has a thread of its own in the server.** On Windows a read from a process blocks its thread. With the thread pool capped at
  8, 15 long calls left none to answer even a ping.
- **Cancelling a call ends its process**, also when the command never looks at its token. A process also ends when its server does.

## Consequences

- Measured, native AOT, Windows, on a busy computer. The time of an ordinary call in milliseconds, median, before and after: `snip json -n 1+1`
  9 and 60, a small `snip data` 3 and 11, `snip search` over 60 files 165 to 250 and 450 to 590. A new process has nothing warm, as `snip` at
  the command line has not. Run on the installed runtime instead of native AOT, a call takes some hundreds of milliseconds.
- Some calls that a whole computer's memory allowed are now refused. In a 2 GB job a call gets 350 to 470 MB, and `length` of a 100 MB JSON file,
  which the old server answered there, needs more. Most other commands answered as before on files of 100 MB. The largest share, 2 GB, takes
  some 6 GB free; it was not measured.
- With ten long calls in progress, a small computer refuses even a small call as "not started": Linux containers of 1,200 MB and less did, and
  those of 1,300 MB and more answered it. The error names the 32 MB that were not left, and says when to call again.
- The 16 MB cost no time that could be told from noise. Median of 7 calls on the installed runtime in a Linux container, in milliseconds, with
  160 MB (set by hand, in place of a processor with a large cache) and with 16 MB: `snip json -n 1+1` 442 and 440, an array of 1.5 million
  numbers in jq 592 and 604, `tac` of 200,000 records 1,024 and 1,050, `snip search` of the same file 760 and 601.
- On the installed runtime in a small Linux container, a call that runs out of memory took 3 to 32 seconds to end, on a busy computer, and one
  ended by the runtime's own abort. Its error then gives the exit code instead of naming memory.
- Commands that end a server no longer do, but still end `snip` itself (BL-871).
- Not protected: memory outside the managed heap, such as thread stacks, is not counted. Other programs, or a second server, may take the
  memory after it was measured. In a Windows job the runtime sees the job's limit but not what the job's other processes use. When the
  whole computer has none left, the operating system decides which process fails.
- A call may still use a processor until it is cancelled; 16 of them leave no room for others, as in ADR-0348.
- Where no process may be started, every call fails with an error that says so.
