---
id: BL-159
title: Port fzf --man: snip fuzzy --man prints fzf 0.76.0 man page source
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-079]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfManualText.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-159 — Port fzf --man: snip fuzzy --man prints fzf 0.76.0 man page source

## Goal

snip fuzzy --man prints what fzf 0.76.0 --man prints (the man page source, starting `.ig`) with exit 0, instead of reporting not yet ported.

## Context

BL-079 wired filter mode; FzfCommand answers --man through NotYetPorted (FzfFilterMode.Handles). Measured: `fzf --man` prints the roff source of fzf.1 to a pipe and exits 0; the last of --version/--help/--man/--bash wins (Snip.Fzf.Options models that). Measure the bytes from the pinned binary (Get-UpstreamBinaries.ps1), including whether it pages or differs by platform. fzf is MIT (Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md).

## Acceptance criteria

- [x] snip fuzzy --man prints the same bytes as the pinned fzf --man, exit 0, checked by a unit test against the embedded text's first and last lines.
- [x] snip --ai-help lists --man.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary passes every gate.

## Notes

- Measured fzf 0.76.0 `--man` (stdout a file, stdin empty). Windows binary: the roff source, 88,609 bytes, 2,475 LF lines, `.ig` ... `.SH LICENSE\nMIT\n`, SHA-256 6229503..56ae, empty stderr, exit 0. Linux binary under WSL Ubuntu with `man` installed: man's rendered text (99,537 bytes), since fzf's main.go runs `man <tempfile>` and prints the source only when that fails.
- Decided (ADR-0155): snip always prints the source and never runs `man`; the rendered text is the local man/groff's output, not fzf's. Byte-identical to fzf.exe through `snip fuzzy --man` on Windows (cmp).
- Licence: fzf is MIT; the manual page carries the MIT notice in its own `.ig` block and LICENSE section, so it ships with the embedded text.
- FzfFilterMode.Handles no longer checks ShowManual: FzfCommand answers --man before it.
- ADR-0155 and its README row were added outside `touches` (new file plus a merge=union line; no task in Doing touches them).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 0553f6ce 66c37e41 a0de1409.
- 2026-12-18: Doing -> Done. snip fuzzy --man prints fzf 0.76.0's manual page source byte for byte, exit 0
