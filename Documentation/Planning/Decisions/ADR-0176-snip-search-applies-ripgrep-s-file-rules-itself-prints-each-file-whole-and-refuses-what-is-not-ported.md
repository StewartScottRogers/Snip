# ADR-0176 — snip search applies ripgrep's file rules itself, prints each file whole, and refuses what is not ported

- **Status:** Accepted
- **Date:** 2026-12-21
- **Decided by:** Claude under Stewart's delegation (BL-066)

## Context

`snip search` composes Options, Matcher, Searcher and Printer over Snip.Walk, Snip.Ignore and Snip.Globset. The parts
were built before anything used them together. Behaviour was measured on the pinned rg 16.0.0 (Windows x64).

## Decision

- The shared walk is given no ignore rules. In ripgrep a `-g` glob or a selected type keeps an entry that an ignore file
  or its hidden name would skip, which `WalkOptions.Ignore` cannot express. `EntryRules` decides in ripgrep's order:
  `-g`, then ignore files, then types, then hidden.
- Each file's output is built whole and written at once, as ripgrep's threads do, also with one thread. `ResultWriter`
  writes the separators between files, the binary file message and the `--stats` totals.
- An option whose part does not exist yet is refused: `snip search: X is not yet ported from ripgrep.`, exit 2. These are
  `-U`, `--null-data`, `--regex-size-limit`, `-r` with a group other than `$0`, `--debug`, `--trace`, `--color=always`
  and `ansi`, `--colors`, `--hyperlink-format` and `--hostname-bin`. `--dfa-size-limit` is accepted, because it never
  changes a result.
- `--help`, `--version` and `--generate` print the pinned Windows binary's own text. That text names options Snip
  refuses; `snip --ai-help` says which. Elsewhere the same text ends its lines with a line feed.
- Whether standard input is a file or pipe, and which file standard output is, are asked of the operating system, as
  ripgrep does: a search without a path reads piped input, and never searches its own output file. For the .NET API and
  the MCP server, input that is not empty counts as piped.

## Consequences

- A very large file or endless standard input prints nothing until its search ends, and its matches are held in memory.
- When the reader of a pipe has gone, the search stops and exits as rg does: 1 on one thread, unless a file was printed whole
  before, and 0 on several threads once a file has matched (ADR-0192, BL-492).
- `--json` always gives `binary_offset` as null, and `--stats` counts bytes differently in some files with a NUL byte or
  in UTF-16, until the printer and searcher parts tell more.

## Amendment, 2026-12-22: colour and hyperlinks are ported (BL-118)

`--color=always` and `ansi`, `--pretty`, `--colors`, `--hyperlink-format` and `--hostname-bin` are no longer refused.
`RipgrepPrinterColours` resolves them once for each run. The binary file message colours and links its path as the printer
does, and the bytes `--stats` counts as printed leave the escape sequences out.

## Amendment, 2026-12-23: -U and --null-data are ported (BL-479)

`-U`, `--multiline-dotall` and `--null-data` are no longer refused (ADR-0301).
