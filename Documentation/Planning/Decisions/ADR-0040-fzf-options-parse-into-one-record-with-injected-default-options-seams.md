# ADR-0040 — fzf's options parse into one record, with the default options read through injected seams

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-076)

## Context

`snip fuzzy` takes fzf 0.76.0's options (ADR-0002). The first port covers `--filter` only, but fzf
accepts and checks every option whatever the mode, so a script that passes `--height=40%` or a
malformed `--bind` must get fzf's answer. fzf reads `FZF_DEFAULT_OPTS_FILE` and `FZF_DEFAULT_OPTS`
before the command line, and `SnipInvocation` has no environment seam.

## Decision

`Snip.Fzf.Options` parses into one immutable `FzfOptions` record with fzf's defaults:

- Every option is one entry in `FzfOptionTable`: how it takes its value (flag, required,
  optional string, optional integer, value list) and its effect. The lexer follows fzf as measured:
  `--name=value`, `--name value` (a required value may start with `-`), short options with an
  attached value only for `-q`, `-f`, `-n`, `-d` and `-m`, no short clusters (`-ie` is unknown),
  an optional string takes the next argument unless it starts with `-` or `+`, an optional integer
  takes it only when it is an integer, `--` is skipped, and a value on a flag is
  `unexpected value for --name: value`.
- The headless options land in typed fields; the interactive finder's options are kept as given in
  `InteractiveSettings`. Their simple values (integers, `--height`, `--min-height`, `--layout`,
  `--wrap`, label positions, `--id-nth`) are checked here with fzf's messages; the grammars of
  `--color`, `--bind`, `--expect` keys, `--preview-window`, border styles and the rest are BL-099.
- `FzfOptionsParser.Parse` takes the environment lookup and the file reader as functions; the
  wiring (BL-079) passes the real ones. Errors carry fzf's prefixes: the file's path for an error in
  the file, `$FZF_DEFAULT_OPTS_FILE: open PATH: ERROR` when it cannot be read (the reader supplies
  the operating system's text), `$FZF_DEFAULT_OPTS: ` for the variable. Lines of the file starting
  with `#` are comments. The variable and the file split like a shell (quotes, backslashes);
  an unclosed quote is `invalid command line string`.

## Consequences

The record is the single input BL-079 maps to the Filter and Query settings. fzf's hidden options
measured on the pinned binary (`--no-*` forms, `--phony`, `--sort[=N]`, `+c`, `+2`) are accepted
too, so default options written for fzf do not fail under snip.
