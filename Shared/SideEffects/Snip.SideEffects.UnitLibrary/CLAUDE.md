# Snip.SideEffects.UnitLibrary

The gate every port passes before it writes a file, starts a program or takes over the terminal, so that a host whose
caller is not the user, the MCP server, can have all of that refused below argument parsing (ADR-0213).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References only the BCL. Nothing is refused unless `SideEffectGate.StartRefusing` is in force, so the console and the
  .NET API are not affected.
- Code that writes a file or starts a program calls the gate first, at the last place before the operating system: it
  throws (`ThrowIf...`), or, where the port has its own answer for a failure, returns the reason (`Find...`).
- Call it outside a `try` that would reword the exception. Either way the scope keeps the first refusal, so the host
  reports it even when the port swallows the failure.
- The scope follows the execution context into threads and tasks. Never start work with `UnsafeStart`,
  `UnsafeQueueUserWorkItem` or `ExecutionContext.SuppressFlow` in a port: it would escape the gate.
