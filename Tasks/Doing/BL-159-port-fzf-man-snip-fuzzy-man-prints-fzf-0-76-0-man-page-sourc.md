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
completed:
---
# BL-159 — Port fzf --man: snip fuzzy --man prints fzf 0.76.0 man page source

## Goal

snip fuzzy --man prints what fzf 0.76.0 --man prints (the man page source, starting `.ig`) with exit 0, instead of reporting not yet ported.

## Context

BL-079 wired filter mode; FzfCommand answers --man through NotYetPorted (FzfFilterMode.Handles). Measured: `fzf --man` prints the roff source of fzf.1 to a pipe and exits 0; the last of --version/--help/--man/--bash wins (Snip.Fzf.Options models that). Measure the bytes from the pinned binary (Get-UpstreamBinaries.ps1), including whether it pages or differs by platform. fzf is MIT (Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md).

## Acceptance criteria

- [ ] snip fuzzy --man prints the same bytes as the pinned fzf --man, exit 0, checked by a unit test against the embedded text's first and last lines.
- [ ] snip --ai-help lists --man.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 0553f6ce 66c37e41 a0de1409.
