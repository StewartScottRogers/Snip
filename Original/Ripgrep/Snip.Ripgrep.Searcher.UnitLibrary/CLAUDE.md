# Snip.Ripgrep.Searcher.UnitLibrary

Searching a file or stream: line handling, context lines, binary detection, encodings. Part of the ripgrep port behind `snip search`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Side effects

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213).
