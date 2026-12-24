# ADR-0010 — How the snip-mcp host is wired

- **Status:** Accepted; amended by ADR-0353 (each call runs in a process of its own, and `Program` starts either the server or such a process)
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

`Snip.Mcp` joins the protocol (ADR-0006) to the tools (ADR-0007). Four points were open: how a
command's result travels in an MCP result, what the process exits with, whether file access is
confined as Curl.Mcp confines it, and how the entry point meets the coverage gate.

## Decision

1. A tool's result carries the JSON object of exit code, standard output and standard error twice: as
   a text block and as `structuredContent`. MCP recommends both, so that a client that reads only text
   still gets the whole result.
2. The process exits 0 when its input ends, and 1, with one line on standard error, when a stream
   fails, such as a client that has gone away. It takes no options and reads no settings.
3. File access is not confined. A tool does what the same `snip` command line does, with the rights of
   the user who started the server, and the README says so. Curl.Mcp confines files to a root it is
   given; Snip's commands take paths in ten upstreams' own options, so a check in the host could not
   see every path a command reaches.
4. `Program` holds one expression, which passes the process's standard streams to `SnipMcpHost`, and is
   excluded from coverage: a unit test cannot replace those streams. `SnipMcpHost` takes its streams as
   parameters and is measured like any other code, and `Snip.Mcp.IntegrationTests` runs the built
   program.

## Consequences

Good: the host holds no logic beyond the joining, and one integration test proves the real process.
Bad: each result is sent twice, and an agent that must not read some files has to be kept from them by
its client or by the user account the server runs under.
