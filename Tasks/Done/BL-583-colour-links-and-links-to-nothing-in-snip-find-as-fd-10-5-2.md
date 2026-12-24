---
id: BL-583
title: Colour links and links to nothing in snip find as fd 10.5.2 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-427]
touches: [Original/Fd/Snip.Fd.Output.UnitLibrary, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Documentation/Product/Upstreams/Fd.md, Documentation/Planning/Decisions/ADR-0020-fd-colours-from-ls-colors-and-fds-own-table.md, Documentation/Planning/Decisions/ADR-0324-snip-find-colours-links-modes-and-special-files-as-the-lscolors-crate-does.md, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-583 — Colour links and links to nothing in snip find as fd 10.5.2 does

## Goal

`snip find --color always` colours a symbolic link, followed or not, and a link whose target is missing with fd 10.5.2's bytes.

## Context

ADR-0020. `FdColourTable` reads only `di`, `fi`, `ex` and suffixes from `LS_COLORS`, so a link is coloured as a plain file.
Measured on fd 10.5.2 for Windows, `LS_COLORS` not set: a link to a file or directory is `\e[38;5;203mdl\e[0m`; a link to nothing, or
one of two links to each other, is `\e[48;5;203;38;5;16mbroken\e[0m`, with and without `-L`. With `-L` a link that can be followed takes its
target's colour. With `LS_COLORS=or=31:ln=36:mi=35:fi=32`, a link is 36 and a link to nothing 31.

## Acceptance criteria

- [x] Unit tests in Snip.Fd.Output.UnitTests pin the colours of a link and of a link to nothing, from fd's own table and from `ln` and `or` in `LS_COLORS`, measured on fd 10.5.2.
- [x] Unit tests in Snip.Fd.UnitTests pin `snip find --color always` on a link, a link to nothing and, with `-L`, a followed link.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.Output.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-427.
- Widened `touches`: the rules come from the `lscolors` crate, so its licence is recorded in `Fd.md` and `THIRD-PARTY-NOTICES.txt`; and the
  colours need an entry's kind and mode, which new files in Snip.Fd.UnitLibrary read. No other task in Doing named these files.
- Correction to Context: with `-L`, fd reports a link in a loop as an error and does not list it, on Linux and on Windows. Without `-L` it is `or`.
- Decisions and what `LS_COLORS` holding escape sequences, `ln=target` and malformed entries does: ADR-0324. fd drops such a style; it never
  prints the sequence.
- Compared with fd 10.5.2, exit code, stdout and stderr, lines sorted because fd's order varies:
  - Linux (musl release, ordinary user), 466 command lines on a tree with symbolic links (to a file, directory, link, itself, a loop of two,
    nothing, below a directory that may not be entered, an unreadable file, a pipe, socket and device), modes and hard links: 53
    `LS_COLORS` values with and without `-L`, then `--color` by `-L`, `-0`, `-a`, `-t`, `-d`, and search paths that are links. No colour
    differed. 58 lines differed for other causes: `-a` with a search path that is a link (BL-787), `-t x` (BL-786), `--format` (BL-784)
    and the order of `-X`'s arguments (ADR-0024). fd's musl text for ELOOP was read as glibc's.
  - Linux, 24 command lines at a pseudo-terminal with `NO_COLOR` unset, empty and `1`: no difference.
  - Windows, junctions and symbolic links, `--color` by the same options and 14 `LS_COLORS` values, 130 command lines: no colour differed; a search path
    that is a junction to nothing (BL-787) and `-t x` (BL-786) did, and `-a -0` in order only.
- Names that are not UTF-8: a file is plain in both, but fd colours such a link and Snip does not (BL-788). Names starting with a dash are BL-584.
- `--format` is not taken by `snip find` yet; the formatter leaves it uncoloured, as fd does (BL-784).
- Not compared: macOS; whether a device or socket on Windows has a colour.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: eb114df8 6822fbbc ba4c5528.
- 2026-12-23: Doing -> Done. snip find colours links, links to nothing, modes and special files with fd 10.5.2's bytes, compared on Linux and Windows.
