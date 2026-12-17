# Snip.Output.UnitLibrary

Shared output helpers for every port (ADR-0006):

- `OutputFormatParser` reads Snip's `--output text|json` extension into an `OutputFormat`.
- `TextLineWriter` writes lines ended by a line feed, or another terminator such as NUL.
- `JsonLineWriter` writes one compact JSON value per line from source-generated type information.
- `ColorDecision` turns a `ColorMode`, the environment (`NO_COLOR`) and terminal detection into colour on or off.

Path display is not built yet (BL-005).

Terminal detection and the environment are passed in; nothing here reads the process. A port
whose upstream decides differently follows its upstream, not these helpers (ADR-0002).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
