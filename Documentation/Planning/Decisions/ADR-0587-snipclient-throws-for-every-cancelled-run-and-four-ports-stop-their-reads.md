# ADR-0587: SnipClient throws for every cancelled run, and csvkit, duff, eza and ripgrep stop their reads

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1023)

## Context

A .NET program that gave `SnipClient.RunAsync` a cancelled token got a result from `csv`, `duplicates`, `list` and `search` of standard input,
while the other commands threw (reported by Snippy). ADR-0381 says a cancelled run has no exit code.

## Decision

1. **The host keeps the contract.** `SnipClient` runs no command for a token that is already cancelled, and throws
   `OperationCanceledException` after a run whose token was cancelled meanwhile, however the command ended. No command has to be trusted for this.
2. **The four ports stop early where they read**, with `Snip.Cancellation`: csvkit and ripgrep at each read of standard input; duff at each name,
   path and read of a file; eza at each read of standard input and each entry. What they do between reads in memory runs to its end.
3. **Only reads are stopped.** Writes of files are not given the token, so cancelling adds no point at which a file can be left half written.

## Consequences

- A command that ran to its end has written its files, although the caller gets `OperationCanceledException`.
- `csv` with a file operand, and `list --code`, return late when cancelled. Stopping them sooner is work in their parts.
