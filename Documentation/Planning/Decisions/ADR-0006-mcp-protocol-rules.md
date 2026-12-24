# ADR-0006 — Write the MCP protocol by hand, and how it treats each message

- **Status:** Accepted; amended by ADR-0348 (at most 16 tool calls at once) and ADR-0353 (a cancelled call's process is ended)
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

`snip-mcp` needs the stdio transport of the Model Context Protocol and only its tools. An MCP SDK
would be a package, which Snip does not take, and the server must run as native AOT. The protocol
leaves some behaviour to the server, so it is settled here.

## Decision

`Snip.Mcp.Protocol` reads and writes one JSON-RPC 2.0 message per line and answers `initialize`,
`ping`, `tools/list`, `tools/call` and `notifications/cancelled`.

- **Versions.** It answers with the client's revision when that is 2024-11-05, 2025-03-26,
  2025-06-18 or 2025-11-25, and otherwise with 2025-11-25. What it implements is written the same
  way in all four.
- **No batches.** A JSON array is an Invalid Request. Only revision 2025-03-26 asks a server to
  accept batches, and the next revision removed them.
- **No enforced order.** A request before `initialize` is answered: no answer depends on it.
- **Errors.** A line that is not JSON gets -32700, a message that is not a request -32600, an unknown
  method -32601, and wrong parameters or an unknown tool -32602. The session then goes on. A
  notification the server does not know is ignored.
- **Tool failures are results.** A tool that throws gives a result with `isError` true, so the model
  can read what went wrong.
- **Tool calls run at once.** Each runs on its own task, so a slow tool holds up neither other calls
  nor its own cancellation. Responses can therefore come out of order. A cancelled call gets no
  response. A second call with the id of one in progress is an Invalid Request.
- **End of input.** The server answers the calls in progress, then stops.
- **Line limit.** A line longer than 4 MiB is an Invalid Request, so one message cannot take
  unbounded memory.
- **Arguments are not validated** against a tool's schema; the tool checks its own.
- **Coverage.** `McpJsonContext` is excluded from coverage. The System.Text.Json source generator
  writes its body, with branches no test can reach. It holds no hand-written member.

## Consequences

Good: no package, no reflection, and a small library whose whole behaviour the unit tests replay over
in-memory streams. Bad: a new MCP revision has to be added by hand, and a 2025-03-26 client that
sends batches is refused.
