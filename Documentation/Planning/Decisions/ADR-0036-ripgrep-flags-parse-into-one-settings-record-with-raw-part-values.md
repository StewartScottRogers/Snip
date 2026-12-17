# ADR-0036 — ripgrep's flags parse into one immutable settings record, keeping part-specific values raw

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-058)

## Context

`snip search` takes ripgrep 16.0.0's flags (ADR-0002). The Matcher, Searcher, Printer and file
type parts each read some of them, and they are built by different lanes at the same time. Some
values are validated by ripgrep only where they are used: encodings (`-E`), colour specs
(`--colors`), hyperlink formats, file type definitions, and the escapes in separators.

## Decision

`Snip.Ripgrep.Options` (folder `Flags`) parses `RIPGREP_CONFIG_PATH` and the command line into one
immutable `RipgrepSettings` record, one property per setting, with ripgrep's defaults:

- Each flag and each negation is one entry in a table (`RipgrepFlag`), applied in order with a
  `with` expression, so "last flag wins" falls out of the order. The lexer follows ripgrep as
  measured: `--name=value`, `--name value`, short clusters (`-inm3`, `-m=3`), `--x` as `-x`,
  a value may start with `-`, `--` ends the flags.
- Numbers, sizes, choices, `--engine`, `--path-separator` and the `-u` limit are validated here,
  with ripgrep's measured error texts. Values another part validates are kept as given:
  `-E`, `--colors`, `--hyperlink-format`, `-t/-T/--type-add/--type-clear` (as an ordered list of
  `RipgrepTypeChange`, for BL-059), and the separators (escapes unprocessed).
- `-A`, `-B` and `-C` are kept apart (ripgrep lets `-A`/`-B` win over `-C` in any order); a later
  `-A`, `-B` or `-C` turns `--passthru` off, as measured.
- `-u` applies `--no-ignore`, then `--hidden`, then `--binary`, and a fourth is
  `error parsing flag -u: flag can only be repeated up to 3 times`.
- The config file is read through the `IRipgrepConfigFileReader` seam, which returns the OS
  error text ripgrep prints; the command wiring implements it over the real file system. Lines
  are trimmed; blank lines and lines starting `#` are skipped. A file that cannot be read adds
  `rg: failed to read the file specified in RIPGREP_CONFIG_PATH: <path>: <error>` to the
  result's messages and the parse goes on. `--no-config` on the command line skips the file.

## Consequences

Parts take `RipgrepSettings` and never re-parse arguments. A part that needs a value validated
raises ripgrep's error itself, so each error text stays beside the code that understands it.
