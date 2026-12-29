# ADR-0580 — A macOS worker is started with its heap limit, and no MCP call outlasts two hours

- **Status:** Accepted; amends ADR-0353 and ADR-0459
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1016)

## Context

On macOS a worker told to hold 80 MB and to run `[range(1000000000)]|length` did not end. Its stacks (CI run 52544926243) showed
it collecting garbage with a physical footprint of 2.5 GB: it had no limit at all, and never reached the breakpoint of ADR-0577.

The runtime's collector re-reads the heap limit in `GC.RefreshMemoryLimit` only where it is built with regions
(`gc/gc.cpp`, `refresh_memory_limit`, release/10.0), and it is not on Apple systems (`gc/gcpriv.h`). The call returns without an
error. So since ADR-0353 no MCP call on macOS had its memory limit, in 0.1.0-preview.6 too; by the source the native AOT build is
no different, which was not measured on it. The tests of calls that hold too much did not show it: they give the server a
`DOTNET_GCHeapHardLimit`, which its workers started with.

A first answer, that CoreCLR's Mach exception port takes the collector's breakpoint, was wrong: the setting that leaves
breakpoints to the signal (`PAL_MachExceptionMode=2`) changed nothing, and is not used.

## Decision

- **On macOS the server starts each worker with `DOTNET_GCHeapHardLimit` set to its call's share**, and the worker restores the
  user's value, as for the other variables. So no worker waits there: each is started when its call has come.
- **The server ends a call that has not been answered after 2 hours**, whatever its worker is doing. ADR-0459 ends only a worker
  that uses no processor time, so one that goes on without end was ended only if the client cancelled the call. This amends "not
  a limit on the whole time of a call": two hours is far longer than a client waits for an answer, and a command that takes longer
  is for the command line.
- **The server does not measure its workers' memory.** On macOS the resident size stayed near 300 MB while the footprint passed
  2.5 GB, so it would take calls of the system to see it, and a sample comes late. The runtime's limit, once it has it, does this.

## Consequences

- A call on macOS also waits for its process to start. Not measured.
- An MCP call that would work for more than two hours is stopped. `snip` and the .NET API have no such limit.
- `SnipMcp_CallThatHoldsTooMuchMemoryOfAServerWithNoHeapLimit_IsAnError` fails where a worker gets no limit.
