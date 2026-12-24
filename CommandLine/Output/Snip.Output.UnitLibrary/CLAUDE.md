# Snip.Output.UnitLibrary

Shared output helpers: result lines, colour decisions and path display.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Read no ambient state: the native separator, environment variables and the terminal check
  are passed in (ADR-0021), so every platform's answer is unit tested on every platform.
- Output stays the upstream's bytes: no command takes an `--output` option of Snip's own (ADR-0386).
