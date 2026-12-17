# ADR-0106: Miller's main flags parse in two passes through injected seams

Status: Accepted. Decided by Claude under Stewart's delegation, 2026-12-17 (BL-167).

## Context

`Snip.Miller.Options` ports mlr 6.24.0's command-line parsing (`pkg/cli/option_parse.go`,
`pkg/climain/mlrcli_parse.go`, `mlrcli_mlrrc.go`, `mlrcli_shebang.go`, `pkg/lib/getoptify.go`).
Upstream reads the environment and files directly, asks each verb where its own arguments end,
and keeps colours, inference and similar settings in process-wide state.

## Decision

- `MillerCommandLineParser.Parse` keeps upstream's two passes: pass one expands a leading `-s`,
  splits bundled flags (`Getoptify`), checks every main flag, splits the chain on `then`/`+`, and
  takes the rest as file names; pass two reads `.mlrrc` (MLRRC, else HOME, XDG_CONFIG_HOME or
  HOME/.config, then `./.mlrrc`, with `--profile` sections) and applies the flags in order.
- Everything outside the process comes through `MillerOptionSeams`: an environment lookup, a
  whole-file reader that returns Go's error text, and a `MillerVerbScanner` delegate through
  which each verb says where its arguments end. Verb arguments stay raw in `MillerVerbSegment`.
- Settings upstream keeps globally (colours, type inference, record hashing, `--no-shell`,
  `--tz`) are properties of `MillerOptions`. Separators are stored as given after name lookup
  (`semicolon` to `;`); per-format defaults and backslash decoding are left to the finalization
  step (filed as its own task).
- Where upstream panics (`--fixed` last, `--mload` without `--`) Snip reports the missing-argument
  or `must be terminated by "--"` message and exits 1 instead of reproducing a Go stack trace.
- Colour arguments are validated from measurement, not lumin's source (its licence is not
  recorded): `-`-joined parts, each a name from `mlr --list-color-names`, `plain`, or a decimal
  64-bit integer.
- A flag in `.mlrrc` that asks for information (`list-color-names`) is taken as handled and
  ignored rather than printing; upstream would print and exit 0.
- Each flag section builds its list from closure-making helpers or lists of at most four
  lambdas, because every non-capturing lambda adds a cached-delegate branch to the method that
  creates it and the complexity gate is 10.

## Consequences

The command hub (`Snip.Miller.UnitLibrary`) supplies the seams, prints the help/usage the
`Information` and `Usage` outcomes name, and runs finalization before building readers and writers.
