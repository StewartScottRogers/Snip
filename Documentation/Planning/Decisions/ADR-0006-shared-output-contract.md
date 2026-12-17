# ADR-0006 — Snip.Output writes line feeds, JSON lines and colour the same way everywhere

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

Every port writes results through `Snip.Output`. ADR-0002 keeps the upstream's own output as the
default and allows structured JSON as a documented extension where the upstream has none. The shape
of that extension, the line endings and the default colour rule need one answer.

## Decision

- `--output` accepts exactly `text` (the default) and `json`. It is an extension, offered only by a
  port whose upstream has no JSON output and no `--output` option of its own.
- JSON is written as JSON lines: one compact value per line, so a consumer can read results as they
  arrive and a cancelled run leaves whole lines. The caller passes source-generated type information
  (Native AOT); the caller's indentation and encoder settings are ignored.
- Most characters outside ASCII are written as themselves. An unpaired surrogate becomes `\uFFFD`, so
  one odd Windows file name does not stop a run.
- Lines end with a line feed on every platform unless the port names another terminator.
- Automatic colour needs a terminal and a `NO_COLOR` that is unset or empty (https://no-color.org).
  An explicit always or never wins over both.

## Consequences

Good: ports share one tested contract, and tests need no terminal or environment.
Bad: these rules are Snip's own, not measured from an upstream. A port whose upstream ends lines or
decides colour differently must follow its upstream instead of using the shared default.
