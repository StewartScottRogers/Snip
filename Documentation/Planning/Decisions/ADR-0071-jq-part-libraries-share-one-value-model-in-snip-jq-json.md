# ADR-0071 — jq's part libraries share one value model in Snip.Jq.Json

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-026)

## Context

`Original/Jq/` was scaffolded with Lexer, Parser, Evaluator, Options and four Builtins libraries
(Dates, Math, Paths, Strings), none referencing another. Every one of them except Lexer and
Options works on jq values, and jq's values have behaviour of their own that the pinned jq-1.8.2
binary shows (Documentation/Product/Upstreams/Jq.md): number literals keep their text
(`1.000` prints `1.000`, `1e1000` prints `1E+1000`) until arithmetic turns them into doubles
printed to 17 significant digits; objects keep insertion order until `-S` or `keys`; input
parse errors have exact messages; output has indent, tab, compact, ASCII, sort-keys, colour
(`JQ_COLORS`), `--seq` and `--stream` forms. No scaffolded library owns that, and putting it in
the Evaluator would make every Builtins library depend on the whole interpreter to read a value.

## Decision

- A new part library, `Snip.Jq.Json`, owns jq's value model, the JSON text reader (concatenated
  values, `--seq`, `--stream`, `-R`, `-s`, jq's parse error messages) and the writer (every
  output option above). It references nothing but the BCL.
- `Snip.Jq.Lexer` references nothing; `Snip.Jq.Parser` references Lexer.
- `Snip.Jq.Evaluator` references Parser and Json. It defines the interface a builtin function
  implements and a catalogue the host fills, and it ports `src/builtin.jq`'s jq-defined builtins
  and the core C builtins (`length`, `keys`, `type`, `error`, `path`, `getpath`, `input`, ...)
  that the language itself needs.
- Each `Snip.Jq.Builtins.*` library references Evaluator and Json and implements its family of C
  builtins against the Evaluator's interface, one file per builtin.
- `Snip.Jq.Options` references Json only (to parse `--argjson` and `--jsonargs` values).
- `Snip.Jq.UnitLibrary` wires them: it registers every Builtins library in the Evaluator's
  catalogue, reads the inputs, writes the outputs and returns jq's exit codes.
- Regular expressions (`test`, `match`, `capture`, `sub`, ...) translate Oniguruma syntax to
  `System.Text.RegularExpressions` in `Snip.Jq.Builtins.Strings`, measured against jq-1.8.2.

## Consequences

The Json, Lexer and Options tasks start at once and in parallel; Parser follows Lexer; Evaluator
follows Parser and Json; the four Builtins tasks run in parallel after Evaluator; wiring follows
all of them. The bundled third-party code in jq (dtoa, decNumber, NetBSD strptime) is not
translated: Json formats numbers and Builtins.Dates parses dates from the BCL and measurement.
