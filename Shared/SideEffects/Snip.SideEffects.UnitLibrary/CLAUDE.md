# Snip.SideEffects.UnitLibrary

The one place Snip's commands start a program or create, change or delete a file (ADR-0187): `SideEffectGate.ForThisProcess`.
The console and the .NET API leave it open. The MCP server closes it before its first call, and nothing opens it again.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- A shared layer that every port may reference. Make a change its own task.
- The constructor stays internal: a port that could make its own gate could get round the closed one.
- A refusal is a `SideEffectRefusedException`, which derives from `Exception` alone, so that a port's `catch (IOException)` or
  `catch (Win32Exception)` does not take it for an ordinary failure and carry on. A port never catches it.
- `Snip.Composition.UnitTests`' `SideEffectRoutesTests` reads the compiled ports and fails when one goes round the gate.
