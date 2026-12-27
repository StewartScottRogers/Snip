# ADR-0530 — snip data's JSON errors follow mlr's, message by message, from the text snip already writes

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-707)

## Context

With `--errors-json` or `MLR_ERRORS_JSON`, mlr 6.24.0 writes an error that its command-line parser *returns* as a JSON object.
What it prints and exits on by itself stays text, the object's `error` has a `mlr: ` prefix only where mlr's own error has one,
and a verb's near matches come from a table of its flags (`mlr help --as-json`). Snip's libraries give whole lines of standard
error, not error values.

## Decision

- `MillerStructuredError` turns the finished text into the object, so no verb or DSL library changes. It holds two short lists:
  the starts of the messages whose error names `mlr:` itself, and of those mlr only prints (`function name not found`, a file
  that `join` cannot open). An unknown flag or verb is named by `MillerCommandLine`, not read back from the message.
- An unknown input format is the one error of making a reader or writer that mlr returns, so it alone is written as JSON there.
- `MillerVerbOptionNames` holds each verb's flags as mlr's catalogue lists them.
- The variable is read through `UserSettingsGate` (ADR-0440): an MCP call asks with the flag.

## Consequences

A new command-line message that mlr only prints, or whose error names `mlr:` itself, needs its start added to a list. A case in
`MillerErrorsJsonDifferentialTests` shows which. mlr's panics stay snip's short text.
