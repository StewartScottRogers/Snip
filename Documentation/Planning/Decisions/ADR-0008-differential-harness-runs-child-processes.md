# ADR-0008 — The differential harness runs both programs as child processes on fresh fixtures

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

The harness compares a `snip` subcommand with its pinned upstream byte for byte. Snip could run in-process
through `ISnipCommand`, but that has no working directory of its own and writes text, not bytes. Some
commands change the tree they run in (`fd --exec`). Production libraries need 100% coverage from tests
that start no child process.

## Decision

1. Both programs run as real child processes, through the `IProcessRunner` seam. Output is kept as bytes
   and never decoded before it is compared.
2. The fixture is written afresh for each program, at the same path, so neither sees the other's changes
   and absolute paths in the output agree.
3. `ChildProcessRunner`, the one class that starts a process, carries `[ExcludeFromCodeCoverage]` and holds
   nothing else. `Snip.Conformance.IntegrationTests` tests it. No threshold changes.

## Consequences

Good: what is compared is what a user's script would see, and everything but the launch is covered by fast
tests. Bad: each case writes its fixture twice, and changes the two programs make to their trees are not
themselves compared.
