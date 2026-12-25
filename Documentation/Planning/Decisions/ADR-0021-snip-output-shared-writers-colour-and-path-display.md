# ADR-0021 — Snip.Output: JSON lines through Utf8JsonWriter, an injected colour decision, and fd's path display

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation (BL-005)
- **Amended by:** [ADR-0386](ADR-0386-snip-ai-help-promises-only-what-a-command-takes-and-a-test-runs-every-promise.md): no command took `--output text|json`, so `OutputFormatOption` and
  `JsonLineWriter` are removed. What is said of them below no longer holds.

## Context

Every port writes text results, many choose colour from `--color`, and several print paths.
`--output json` is Snip's extension where an upstream has no JSON output (ADR-0002); the text
form stays byte for byte the upstream's. Everything must run under Native AOT with the base
class library only.

Measured with fd 10.5.2 on Windows on 2026-12-16: `--color always` colours even with
`NO_COLOR=1`; output to a pipe under `--color auto` is plain. `src` prints `src\a.rs`, `src/`
prints `src/a.rs`, `./src` prints `./src\a.rs`, the implicit search path prints `src\a.rs`
(and `./src\a.rs` with `-0`), and a directory prints `src\`. `--color auto` on a real terminal
cannot be measured from a lane, which has none.

## Decision

- `OutputFormatOption` and `ColorChoiceOption` read `--output text|json` and
  `--color auto|always|never` case-sensitively, as the upstreams' parsers do.
- `JsonLineWriter` writes one compact JSON value per line, built with `Utf8JsonWriter` or a
  caller's source-generated `JsonTypeInfo<T>`: no reflection, so it is AOT-safe. It uses the
  default encoder, which escapes non-ASCII text; a port whose upstream prints JSON (jq,
  Miller) keeps its own writer for those bytes.
- `ColorDecision` takes the environment reader and the terminal check as delegates, so it reads
  no ambient state: `always` colours, `never` does not, and `auto` colours only when `NO_COLOR`
  is unset (set to any value, even empty, turns colour off, as fd's `var_os("NO_COLOR")` check
  documents) and standard output is a terminal.
- `TextLineWriter` ends each result with a newline or a NUL.
- `PathDisplay` applies ADR-0017's measured rules with the native separator passed in:
  `Join` behaves as Rust's `Path::join`, `StripCurrentDirectoryPrefix` as
  `strip_prefix(".")` (with `/` a separator on every platform), and `Display` strips when asked,
  replaces only the native separator by `--path-separator`, and ends a directory in the active
  separator.

## Consequences

Ports share one tested implementation; fd's own `Snip.Fd.Output` predates this library and may
move onto it in a later task. If a terminal measurement shows `NO_COLOR=` (empty) keeps colour
for some upstream, that port passes its own rule; `ColorDecision` changes in one line.
