# Snip.Mcp.UnitLibrary

Snip's MCP tools: one tool per Snip command, its input schema, and the mapping from a tool call to a SnipInvocation and back to a tool result.

- `SnipToolCatalogue` lists the tools and runs a call; ADR-0007 says why the mapping is as it is.
- `OutputLimit` stops a command that writes more than one call returns. Give a command only `LimitedStringWriter`s, never an unbounded writer (ADR-0348).
- It knows nothing of JSON-RPC or of CommandCatalogue: the host, Snip.Mcp, joins them.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
