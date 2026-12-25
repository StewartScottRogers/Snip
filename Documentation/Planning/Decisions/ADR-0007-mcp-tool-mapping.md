# ADR-0007 — How a Snip command becomes an MCP tool

- **Status:** Accepted; amended by ADR-0348 (a call stopped because it wrote too much is an MCP error) and ADR-0353 (so is one that needed too much memory or failed) and ADR-0440 (a call reads none of the user's settings)
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

`Snip.Mcp.UnitLibrary` offers every `ISnipCommand` as an MCP tool named `snip_<command>`. Four points
were open: what a call carries beside the argument list, what a nonzero exit code means to an MCP
client, how refused arguments are answered, and how a tool's description knows that its command is not
yet ported.

## Decision

1. A call's arguments object holds `arguments`, an array of strings in the upstream's own options
   (ADR-0002), and `standardInput`, a string. Both may be left out. `standardInput` is there because
   jq, fzf, Miller and csvkit read standard input. Any other property is refused, so a misspelt one is
   never ignored in silence.
2. A command that ran is never marked as an MCP error. Its exit code, standard output and standard
   error are returned as they are: ripgrep's exit code 1 means "no match", and no one rule separates
   failure from an answer across ten upstreams.
3. Arguments that break the input schema answer like a usage error: exit code 2, a message on standard
   error, and the MCP error mark, because the command never ran. An unknown tool name has no result at
   all, so that the protocol layer can answer it with a JSON-RPC error.
4. A command is described as not yet ported when its `ISnipCommand.IsPorted` is false. Listing the
   tools reads that member and runs no command.

## Consequences

Good: listing the tools has no side effects and costs the same however slow a command is. Bad: the
description relies on what the command declares, so a port must declare `IsPorted` as true when it
replaces `NotYetPorted.Report`; `IsPorted` is false unless declared, so a port that forgets is
described as not yet ported, never the other way round.
