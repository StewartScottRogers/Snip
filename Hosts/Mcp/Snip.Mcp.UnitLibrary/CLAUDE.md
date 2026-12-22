# Snip.Mcp.UnitLibrary

Snip's MCP tools: one tool per Snip command, its input schema, and the mapping from a tool call to a SnipInvocation and back to a tool result.

- `SnipToolCatalogue` lists the tools and runs a call; ADR-0007 says why the mapping is as it is.
- A call refused by `SideEffectGate` answers with a message, exit code 2 and no output, whatever the command made of the refusal (ADR-0187). `SnipToolLimits` tells of it in each description: add a command's options there when it gains one that runs or writes.
- It knows nothing of JSON-RPC or of CommandCatalogue: the host, Snip.Mcp, joins them.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
