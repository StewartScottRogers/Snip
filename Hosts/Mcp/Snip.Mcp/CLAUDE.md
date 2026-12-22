# Snip.Mcp

The snip-mcp executable (native AOT), packed as the MCP server Snippy.Snip.Mcp. Wiring only.

- `SnipMcpHost` joins `CommandCatalogue`, `SnipToolCatalogue` and `McpServer`; `SnipMcpTool` adapts one tool. ADR-0010 says why.
- `snip_csv` never creates or changes a database file: serve `CommandCatalogue.AllWithReadOnlyDatabaseFiles`, not `All` (ADR-0183).
- Standard output carries MCP messages and nothing else; write diagnostics to standard error.
- The version in `.mcp/server.json` (both places) equals the project's `Version`; Snip.Mcp.IntegrationTests checks it.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
