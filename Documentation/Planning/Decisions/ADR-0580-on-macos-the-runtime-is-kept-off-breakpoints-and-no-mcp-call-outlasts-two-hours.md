# ADR-0580 — On macOS the runtime is kept off breakpoints, and no MCP call outlasts two hours

- **Status:** Accepted; amends ADR-0459 and ADR-0577
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1016)

## Context

On macOS a worker started with `DOTNET_GCBreakOnOOM=1` and built to run on the installed runtime did not end within 120 s of
reaching its memory limit (CI run 52447703107). From the runtime's source (release/10.0), not run by us on a Mac: the collector
makes a breakpoint instruction; CoreCLR listens for breakpoints on a Mach exception port (`pal/src/exception/machexception.cpp`),
which gets it before any signal, so the worker's `SIGTRAP` handler of ADR-0577 is not reached at once. The environment variable
`PAL_MachExceptionMode` with 2 leaves breakpoints out of what the runtime listens for.

**The setting was not enough.** With it the worker still did not end in 120 s, having used 19.0 s of processor time (CI run
52530760372), so it mostly waited. Why is not known; the test now writes the threads' stacks of such a worker on macOS.

The shipped `snip-mcp` is native AOT. Its runtime registers Mach exception ports for bad access and arithmetic only
(`nativeaot/Runtime/unix/HardwareExceptions.cpp`). That alone does not show that it cannot hang as this worker did: whether
it, and 0.1.0-preview.6, can is **not known**.

## Decision

- **The server starts each worker with `PAL_MachExceptionMode=2`**, on every system (only the runtime of macOS reads it), and the
  worker restores the user's value, as for the other variables. The breakpoint then ends the worker as on Linux, with code 5.
- **The server ends a call that has not been answered after 2 hours**, whatever its worker is doing. ADR-0459 ends only a worker
  that uses no processor time, so a worker that went round for ever at a breakpoint or in the collector was ended only if the
  client cancelled the call. This amends "not a limit on the whole time of a call": two hours is far longer than a client waits
  for an answer, and a command that takes longer is for the command line.

## Consequences

- A breakpoint that the runtime itself would have handled in a worker now ends it, and the call says it ran out of memory. No
  production code makes one.
- An MCP call that would work for more than two hours is stopped. `snip` and the .NET API have no such limit.
- `PAL_MachExceptionMode` is a diagnostic setting of the runtime, not a promised interface. The integration test of ADR-0577
  runs a worker with it on macOS and fails if the worker does not end.
