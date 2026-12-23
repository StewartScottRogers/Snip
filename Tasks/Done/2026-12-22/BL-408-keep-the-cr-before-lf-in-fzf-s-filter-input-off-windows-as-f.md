---
id: BL-408
title: Keep the CR before LF in fzf's --filter input off Windows, as fzf 0.76.0 does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilter.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfCandidateReaderTests.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs, Original/Fzf/Snip.Fzf.Source.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-408 — Keep the CR before LF in fzf's --filter input off Windows, as fzf 0.76.0 does

## Goal

`snip fuzzy -f` drops a carriage return before a newline only on Windows, so on Linux and macOS `printf 'a\r\nb\r\n' | snip fuzzy -f ''` prints `a\r\nb\r\n` as fzf 0.76.0 does.

## Context

fzf's `Reader.feed` (`src/reader.go`, MIT, ADR-0003) sets `trimCR := util.IsWindows()` and never trims under `--read0`. Measured by BL-359 on 2026-12-18 with the pinned fzf 0.76.0: `printf 'a\r\nb\r\n' | fzf -f ''` prints `a\nb\n` with Windows `fzf.exe` and `a\r\nb\r\n` with Linux `fzf` in WSL. `FzfCandidateReader.TrimCarriageReturn` in Snip.Fzf.Filter drops the CR on every system. `Snip.Fzf.Source`'s `FzfReadSettings.FromOptions(options, onWindows)` shows one way to make the platform an injected flag so both arms are tested on any machine.

## Acceptance criteria

- [x] A test in `Snip.Fzf.Filter.UnitTests` pins that a CR before LF is kept when the reader is told it is not on Windows, and dropped when it is, and never dropped under `--read0`.
- [x] `dotnet test Original/Fzf/Snip.Fzf.Filter.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

Filed by BL-359.

`touches` widened on 2026-12-22, with no other task in Doing naming either file: `FzfFilterTests.cs` pinned the dropped CR on every system, so it now has one test per platform, and `Snip.Fzf.Source`'s `CLAUDE.md` said the filter drops the CR everywhere.

Measured on 2026-12-22 in a Linux container with the pinned fzf 0.76.0 and the built `snip fuzzy`: the same bytes from both for `a\r\nb\r\n`, for `a\r\0b\r\n\0` with `--read0 --print0`, and for `a\n\nx\r\na\rb\r`, each with `-f ''`.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 194ea1f5 1f5d4fcf.
- 2026-12-22: Doing -> Done. The filter keeps the CR off Windows; both criteria checked, and the output equals fzf 0.76.0's on Windows and Linux.
