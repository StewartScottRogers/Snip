# ADR-0005 — Prove one vertical slice before fanning out

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation (recommended and approved at setup)

## Context

The project brief warns that ten upstreams hold far more behaviour than a first release needs, and
asks for one command to be proven end to end before a broad port begins.

## Decision

The first milestone is `snip find` (fd) working through all three hosts: `snip find` at the console,
`SnipClient.RunAsync(["find", ...])` in-process, and a `find` tool in `snip-mcp`, with a differential
test against the pinned fd and one verified Snippy cookbook recipe. The shared layers it needs
(`Snip.Globset`, `Snip.Ignore`, `Snip.Walk`, `Snip.Output`) are built in that milestone. Only then
does the board fan out to the other nine upstreams, all at once.

## Consequences

Good: the harness, the hosts, the shared layers and the cookbook pipeline are proven on one command
before nine lanes depend on them. Bad: the first days run fewer lanes than the layout allows.
