---
id: BL-399
title: Match fzf's --filter on --with-nth trailing white space and empty-query --header-lines with --tail
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilter.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfAnsiCodes.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfSgrBackground.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Items/FzfSessionItem.cs, Original/Fzf/Snip.Fzf.Session.UnitTests/Items/FzfSessionItemTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/FzfDifferentialTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-399 — Match fzf's --filter on --with-nth trailing white space and empty-query --header-lines with --tail

## Goal

`snip fuzzy -f` matches the pinned fzf 0.76.0 in two cases BL-354 measured: `--with-nth` match text loses its trailing white space, and an empty query with `--header-lines` and `--tail` skips the header count from the records `--tail` kept.

## Context

Found while building `Snip.Fzf.Session` (BL-354). fzf is MIT (ADR-0003). Measured on 2026-12-18 with fzf 0.76.0, from Git Bash with `MSYS_NO_PATHCONV=1`:

- Input `a b` and `ab`: `fzf -f "'a\ " --with-nth=1` prints nothing, exit 1 (fzf's `transformItem` in `src/core.go` trims the joined fields' trailing white space, keeping any that has a background colour under `--ansi`). `snip fuzzy` prints `a b`, exit 0. Fix in `FzfFilterItem.Create`.
- Input `h1`, `a b`, `c d`, `e f`: `fzf -f '' --header-lines=1 --tail=1` prints nothing, exit 1 (`PassMerger` in `src/merger.go` skips `headerLines` positions of the tail-trimmed snapshot), while `fzf -f e --header-lines=1 --tail=1` prints `e f`. `snip fuzzy` prints `e f`, exit 0, for the empty query. `FzfItemSnapshot.ListedWithoutQuery` in `Snip.Fzf.Session` already follows this rule.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs` pin both measurements above (output and exit code).
- [x] `dotnet test Original/Fzf/Snip.Fzf.Filter.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 69ae7e8d 1f5d4fcf.
- 2026-12-18: Claimed. Re-measured both cases with fzf 0.76.0 (unchanged), plus `--tail` 2, 3 and 10, `--tac`, `' '`, `!zz` and `--no-extended`; read `transformItem` (`src/core.go`), `TrimTrailingWhitespaces` (`src/util/chars.go`), `extractColor`/`interpretCode` (`src/ansi.go`), `PassMerger` (`src/merger.go`) and `ChunkList.Snapshot` (MIT, ADR-0049). `FzfFilterItem` now trims the joined `--with-nth` fields (Unicode white space), and under `--ansi` carries each field's background state from the line and keeps blanks a background colour covers (new `FzfSgrBackground`, `FzfAnsiCodes.StripAndTrimEnd`; 26 SGR forms measured). `FzfCandidateReader.SelectCandidates` skips the header count from the first kept record for an empty query. `FzfSessionItem` no longer re-trims the match text (it undid the background rule), with a test. Widened `touches` to those files (no task in Doing held them). Six rows added to `FzfDifferentialTests` (43/43 pass against fzf 0.76.0). Filter 107 tests and Session 122 green; both libraries 100% line and branch, worst CRAP 10.
- 2026-12-18: Not done here, measured: `--no-sort` without `--tac` ignores `--tail` (fzf's streaming filter: `fzf -f '' --tail=1 --no-sort` prints every line), and fzf carries colour state across lines under `--ansi`; both filed as a follow-up (BL-406).
- 2026-12-18: Doing -> Done. Both measurements pinned and matched; Filter and Session at 100% coverage; 6 new differential rows pass against fzf 0.76.0
