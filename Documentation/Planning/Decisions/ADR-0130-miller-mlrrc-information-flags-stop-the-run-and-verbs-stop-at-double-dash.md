# ADR-0130: Miller's .mlrrc information flags stop the run, and every verb stops its flags at `--`

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-235)
- Amends: [ADR-0109](ADR-0109-miller-options-parse-in-two-passes-through-injected-seams.md)

## Context

BL-235 measured `Snip.Miller.Options`' verb chain, `.mlrrc` reading and option-level errors against
the pinned mlr 6.24.0 (and read `pkg/climain/mlrcli_parse.go`, `mlrcli_mlrrc.go` and
`mlrcli_shebang.go` at tag v6.24.0, BSD-2-Clause). Three findings needed a decision:

1. ADR-0109 took a flag in `.mlrrc` that asks for information (`list-color-names`) as handled and
   ignored it. The binary does not: with `MLRRC` naming a file holding `list-color-names` and
   `ojson`, `mlr --icsv head -n 1 in.csv` prints the colour names and exits 0.
2. Every Miller verb's flag loop ends at `--` without taking it (`head.go`: "All transformers must
   do this so main-flags can follow verb-flags"). The main loop then skips the `--`, parses more
   main flags, and a `then` after them carries the chain on:
   `mlr --icsv head -n 1 -- --ojson in.csv` writes JSON. This is also what makes `-s file then ...`
   work, since `-s` appends `--` after the file's words.
3. `mlr` with no arguments prints the main usage on standard error and exits 1; `mlr --help`
   prints the same bytes on standard output.

## Decision

- `MillerRcLoader` returns the flag's result when a `.mlrrc` line asks for information, and the
  parser answers `MillerCommandLineOutcome.Information` with that request, as for the command line.
  This replaces ADR-0109's "taken as handled and ignored".
- `MillerVerbScanner` implementations stop a verb's arguments before a `--` and leave it on the
  command line; the parser already loops main flags after the chain, as upstream does. The test
  fake (`FakeMillerSeams`) does the same.
- `MillerCommandLine.MainUsage` holds the measured usage text (without its final newline), and the
  `Usage` outcome carries it as `ErrorMessage`, so the command hub writes it to standard error for
  no arguments and to standard output for `--help`.

## Consequences

The verb libraries' argument scanners, wired by BL-176, must stop at `--`; the basic verbs already
do (their parsers break on `--`). The hub prints `ErrorMessage` for both `Error` and `Usage`.
