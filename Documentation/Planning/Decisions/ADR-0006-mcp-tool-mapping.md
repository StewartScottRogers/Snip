# ADR-0006 — How a Snip command becomes an MCP tool

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

`Snip.Mcp.UnitLibrary` offers every `ISnipCommand` as an MCP tool named `snip_<command>`. Four points
were open: what a call carries beside the argument list, what a nonzero exit code means to an MCP
client, how refused arguments are answered, and how a tool's description knows that its command is not
yet ported, since `ISnipCommand` does not say.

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
4. Until `ISnipCommand` says whether a command is ported, a command is described as not yet ported when
   its answer to `--version` is exactly `NotYetPorted.Report`'s. The member that says so, `IsPorted`, is
   BL-028's change to a layer every lane builds on, so it is not made here; once it lands, reading it
   replaces this probe.

## Consequences

Good: a tool's description changes by itself when its port replaces `NotYetPorted.Report`. Bad, until
`IsPorted` replaces the probe: listing the tools runs every command once with `--version`, so every
command must answer that option quickly and without side effects; and a port that does not yet answer
`--version` itself must not hand it to `NotYetPorted.Report`, or its tool is still described as not yet
ported.
