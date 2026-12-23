---
id: BL-408
title: Keep the CR before LF in fzf's --filter input off Windows, as fzf 0.76.0 does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilter.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfCandidateReaderTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-408 — Keep the CR before LF in fzf's --filter input off Windows, as fzf 0.76.0 does

## Goal

`snip fuzzy -f` drops a carriage return before a newline only on Windows, so on Linux and macOS `printf 'a\r\nb\r\n' | snip fuzzy -f ''` prints `a\r\nb\r\n` as fzf 0.76.0 does.

## Context

fzf's `Reader.feed` (`src/reader.go`, MIT, ADR-0003) sets `trimCR := util.IsWindows()` and never trims under `--read0`. Measured by BL-359 on 2026-12-18 with the pinned fzf 0.76.0: `printf 'a\r\nb\r\n' | fzf -f ''` prints `a\nb\n` with Windows `fzf.exe` and `a\r\nb\r\n` with Linux `fzf` in WSL. `FzfCandidateReader.TrimCarriageReturn` in Snip.Fzf.Filter drops the CR on every system. `Snip.Fzf.Source`'s `FzfReadSettings.FromOptions(options, onWindows)` shows one way to make the platform an injected flag so both arms are tested on any machine.

## Acceptance criteria

- [ ] A test in `Snip.Fzf.Filter.UnitTests` pins that a CR before LF is kept when the reader is told it is not on Windows, and dropped when it is, and never dropped under `--read0`.
- [ ] `dotnet test Original/Fzf/Snip.Fzf.Filter.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

Filed by BL-359.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 194ea1f5 1f5d4fcf.
