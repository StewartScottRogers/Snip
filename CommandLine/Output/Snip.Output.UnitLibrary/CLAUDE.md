# Snip.Output.UnitLibrary

Shared output helpers: the --output text|json contract, JSON writing over System.Text.Json, colour decisions and path display.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Read no ambient state: the native separator, environment variables and the terminal check
  are passed in (ADR-0021), so every platform's answer is unit tested on every platform.
- JSON only through `Utf8JsonWriter` or a caller's source-generated `JsonTypeInfo<T>`; never
  reflection-based serialization (Native AOT).
- Text output stays the upstream's bytes; `--output json` is Snip's extension (ADR-0002).
