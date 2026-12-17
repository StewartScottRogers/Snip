---
id: BL-071
title: Wire snip duplicates: DuffCommand composes the duff parts
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-021, BL-069, BL-070]
touches: [Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-071 — Wire snip duplicates: DuffCommand composes the duff parts

## Goal

snip duplicates takes duff 0.5.2's options and prints its output and exit codes, through Console, Api and Mcp.

## Context

duff 0.5.2 is zlib-licensed and its source may be read and translated (Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md). No pinned binary exists: the oracle is the 0.5.2 source tag (ADR-0032), inventory in Documentation/Product/Upstreams/Duff.md. Source: https://github.com/elmindreda/duff/tree/0.5.2/src DuffCommand (Original/Duff/Snip.Duff.UnitLibrary/DuffCommand.cs) still answers through NotYetPorted.Report. It parses duff's getopt string 0HLPad:ef:hl:pqrtvz, collects operands or stdin names (-0), walks directories with -r (-a hidden, -H/-L/-P symlinks, skipping non-regular files with duff's warnings, -q), and composes Grouping (BL-069) and Verification (BL-070). Platform-dependent behaviour (hard links, symlinks, hidden files) is pinned per platform.

## Acceptance criteria

- [ ] DuffCommand parses every duff 0.5.2 option, bundled and with attached or separate arguments, and prints duff's -h and -v text and exit 0.
- [ ] An unknown option, a missing argument, an unsupported -d digest or %d with -t prints duff's text and exits 1; an invalid -l prints duff's warning and carries on.
- [ ] With no operand, file names are read from stdin (null-terminated with -0); directories are skipped with duff's warning unless -r is given.
- [ ] IsPorted is true and AiHelp documents every option and exit code; snip --ai-help shows it.
- [ ] Snip.Duff.UnitLibrary meets the 100% line and branch coverage, complexity and CRAP gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: fa53184a b0f934f0 8daf9432 687191c4 e47c8251.
