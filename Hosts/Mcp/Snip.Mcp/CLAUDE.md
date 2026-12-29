# Snip.Mcp

The snip-mcp executable (native AOT), packed as the MCP server Snippy.Snip.Mcp. Wiring only.

- `SnipMcpHost` joins `CommandCatalogue`, `SnipToolCatalogue` and `McpServer`; `SnipMcpTool` adapts one tool. ADR-0010 says why.
- The program is two: the server, and with `CallWorkerProcess.WorkerArgument` the worker process that answers one call. Never run a command in the server: a call that runs out of memory or stack must end its worker only (ADR-0353).
- `CallWorkerLimits` ends a worker at its first failed allocation, before a command can catch the exception and answer with less. The collector itself does it (`DOTNET_GCBreakOnOOM`): the handler of first chance exceptions needs memory to be called, and a worker waiting for it could collect for ever (ADR-0577). On macOS the server also keeps the runtime off breakpoints (`PAL_MachExceptionMode=2`), or the worker did not end at that one (ADR-0580).
- No call writes a file, starts a program or opens the terminal, and the server starts no program but itself: serve `CommandCatalogue.AllWithoutSideEffects`, not `All` (ADR-0213, ADR-0183).
- Standard output carries MCP messages and nothing else; write diagnostics to standard error.
- The version in `.mcp/server.json` (both places) equals the project's `Version`; Snip.Mcp.IntegrationTests checks it.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
