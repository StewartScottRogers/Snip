---
id: BL-091
title: Port eza's command line into a new Snip.Eza.Options library
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Options.UnitLibrary, Original/Eza/Snip.Eza.Options.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-091 — Port eza's command line into a new Snip.Eza.Options library

## Goal

Snip.Eza.Options parses every option eza 0.23.5 takes into one options record and rejects bad command lines with eza's own messages and exit codes.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Create the project with the new-project skill (Original/Eza/Snip.Eza.Options.UnitLibrary and its .UnitTests, one line each in Snip.slnx). eza's parser is clap: optional-value options (-F, --absolute, --color, --icons, --hyperlink) take the next argument as their value; options override right to left unless EZA_STRICT is set. SnipInvocation has no environment seam: take environment lookups as an injected function inside this library, never a change to Snip.Command.Abstractions.

## Acceptance criteria

- [x] Every option in Eza.md's options table (short, long, = and separate values, bundled short flags such as -1aa) parses into a public options record, with -a counted.
- [x] Unknown options, invalid values (--sort, --color, --time, --time-style, --absolute, -F), non-numeric -L/-w and a missing value produce eza 0.23.5's standard error text byte for byte, measured from the binary, and exit 2.
- [x] EZA_STRICT (and EXA_STRICT) conflicts exit 3 with eza's measured message; COLUMNS, NO_COLOR, EZA_COLORS/LS_COLORS, EZA_ICONS_AUTO, EZA_ICON_SPACING, EZA_GRID_ROWS, EZA_STDIN_SEPARATOR, EZA_MIN_LUMINANCE and EZA_OVERRIDE_GIT are read through the injected lookup, EXA_ fallbacks included.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Options.UnitLibrary passes every gate.

## Notes

- Measured from the pinned eza 0.23.5 binary on 2026-12-17 (Windows, output to a file): every parser error text, the usage-line rules (options in the order last given, a required-value option only once its value arrived, `--all...` for the count, `<FILE>...` once a FILE was given), the clap conflicts (`-d` with `-R`/`-T`, `-t` with `-m`/`-u`/`--changed`/`-U`, exit 2), strict mode (every option alone, twice, with `-l`, and every pair with `-l`), hidden aliases (`--colour`, `--list-dirs`, `--sort` and `--time` value aliases).
- Decision (ADR-0047): values are kept as given (a string, "" for an optional value left out, null when absent); `-L`/`-w` are `ulong` read as Rust reads them; the environment is raw text through the injected lookup, `EZA_` then `EXA_`; strict mode copies eza's quirk that refuses any command line without `--long` ("Option binary is useless without option long") unless `--code` is given; the program name is a parameter, as in fd.
- `JaroSimilarity` is a copy of Snip.Fd.Options' (one upstream never references another, ADR-0004).
- Snip.slnx was already in touches; the ADR and its README row need none. Eza.md is unchanged (outside touches): its exit 2 row does not list the `-d`/`-R` and `-t`/`-m` conflicts, which ADR-0047 records.
- CI on Linux and macOS: the library touches no file system, path or process; the fast tests are green here. Measure-CodeQuality.ps1 -Library Snip.Eza.Options.UnitLibrary: 100% line, 100% branch, 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7c1180bc 49fc4dba e5fdce0a e2685d6e.
- 2026-12-17: Doing -> Done. Snip.Eza.Options parses every eza 0.23.5 option and refuses bad command lines with eza's measured messages and exit codes
