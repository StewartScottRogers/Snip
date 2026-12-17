# ADR-0047 — eza's options follow its parser as measured, keep values as given and read the environment through an injected lookup

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-091)

## Context

`snip list` takes eza 0.23.5's options and must refuse a bad command line with eza's own bytes and
exit code (ADR-0002). eza is EUPL-1.2, so its source is never read (ADR-0003): every rule below was
measured from the pinned `eza.exe` on 2026-12-17. `SnipInvocation` has no environment seam.

## Decision

`Snip.Eza.Options` parses into one `EzaOptions` record through `EzaOptionsParser.Parse(arguments,
programName, lookup)`:

- **Values stay as given.** A value option holds its last occurrence's text (`--sort=mod` stays
  `mod`, a hidden alias the binary accepts), an empty string when an optional value was left out
  (`--color`, `-F`, `--code`), or `null`. The parts that act on a value (sorting, rendering) decide
  what it means; the parser only checks it is one eza accepts. `-a` is a count; `-L` and `-w` are
  `ulong`, read as Rust's `u64::from_str` reads (a leading `+`, its three error reasons).
- **The parser behaves as eza's (clap) does, as measured:** an optional value (`-F`, `--color`,
  `--icons`, `--hyperlink`, `--absolute`) takes the next argument unless it starts with `-`;
  `--code` and `--loc` take one only with `=`; `--color-scale` takes every following argument,
  split at commas; a required value refuses a following option (an unknown one is reported first);
  repeats override, and the usage line names the options in the order last given, a required-value
  option only once its value arrived; `--colour` and `--list-dirs` are hidden aliases; suggestions
  use the Jaro similarity above 0.7 over the visible names and values. `-d` conflicts with `-R` and
  `-T`, and `-t` with `-m`, `-u`, `--changed`, `-U` (exit 2, checked after every argument is read).
  `--help`/`--version` stop reading at once.
- **Strict mode copies the binary, quirk included.** With `EZA_STRICT` (or `EXA_STRICT`) set, even
  empty, eza 0.23.5 refuses every command line without `--long` with "Option binary is useless
  without option long" (exit 3), whether `--binary` is given or not; with `--long` it refuses
  `--across`, then `--oneline`, then `--level` without `--recurse` or `--tree`; `--code` skips
  every check. Snip refuses exactly these.
- **The environment comes through an injected `Func<string, string?>`**, read once into
  `EzaEnvironment` as raw text with each `EZA_` variable falling back to its `EXA_` one. No change
  to `Snip.Command.Abstractions`.
- **The program name is a parameter**, as fd's is: the usage line starts with it (`eza.exe` on
  Windows).

## Consequences

The command hub passes the program name and `Environment.GetEnvironmentVariable`; help and version
text belong to it. Strict-mode rules beyond the measured pairs (every pair of options with `--long`
was run) would need a new measurement.
