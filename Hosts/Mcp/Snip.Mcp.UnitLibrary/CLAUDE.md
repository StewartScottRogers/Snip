# Snip.Mcp.UnitLibrary

Snip's MCP tools: one tool per Snip command, its input schema, and the mapping from a tool call to a SnipInvocation and back to a tool result.

- `SnipToolCatalogue` lists the tools and runs a call; ADR-0007 says why the mapping is as it is.
- `CallWorkerRunner` runs each call in a worker process: `CallMemoryBudget` gives it its memory, `ReadyCallWorkers` keeps the next process started (on macOS it starts each with its call's limit instead, ADR-0580), `CallWorkerProgram` is what the process does, and `CallWorkerMessages` is what the two say to each other (ADR-0353).
- `CallWait` tells from a worker's processor time that its command only waits, as for a pipe without a writer; the runner then ends it (ADR-0459). It ends any call after 2 hours too (ADR-0580).
- `ToolsOffSwitch` is the file that turns all our tools off (Standards/Compatibility.md, point 3). The runner answers no call while it is there, nor after 3 calls in a row found no worker to start.
- An answer is whole or it is an error. Never return a part of one.
- `OutputLimit` stops a command that writes more than one call returns. Give a command only `LimitedStringWriter`s, never an unbounded writer (ADR-0348).
- A call takes options from its arguments alone: `SnipToolCatalogue` runs each command inside `UserSettingsGate.StartIgnoring` (ADR-0440).
- It knows nothing of JSON-RPC or of CommandCatalogue: the host, Snip.Mcp, joins them.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
