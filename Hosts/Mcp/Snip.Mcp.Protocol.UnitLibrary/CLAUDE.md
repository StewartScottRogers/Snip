# Snip.Mcp.Protocol.UnitLibrary

The Model Context Protocol written by hand over the BCL (no MCP SDK, as Curl.Mcp): newline-delimited JSON-RPC 2.0 over a pair of streams, `initialize`, `ping`, `tools/list`, `tools/call` and `notifications/cancelled`, with System.Text.Json source generation for AOT. The protocol's rules and why are in ADR-0006.

- `McpServer.RunAsync` is the entry point; a host gives it its `IMcpTool`s and its streams.
- `McpSession` answers one client. `JsonRpc/` reads lines and messages and knows nothing of MCP.
- At most `McpSession.MaximumCallsInProgress` tool calls run at once, and a reply is built only under the write lock, so that replies do not add up in memory (ADR-0348).
- Every type written to the wire is listed in `McpJsonContext`; never serialize by reflection.
- A message the client got wrong is a `JsonRpcException`; a tool that fails is an `McpToolResult` with `IsError`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
