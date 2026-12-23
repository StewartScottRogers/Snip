# Snip.Fd.Exec.UnitLibrary

--exec and --exec-batch: running a command for each result. Part of the fd port behind `snip find`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Side effects

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213).
