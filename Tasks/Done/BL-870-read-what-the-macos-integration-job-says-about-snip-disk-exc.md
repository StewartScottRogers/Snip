---
id: BL-870
title: Correct the documents and comments that no longer say what Snip does
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-677]
touches: [Documentation/Planning/Decisions/ADR-0264-snip-disk-measures-exclusive-size-after-the-walk-and-opens-no-link-pipe-or-device.md, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduSharedExtentsDifferentialTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ExclusiveUsage/PrivateSizeReader.cs, Documentation/Planning/Decisions, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model/FzfMouseButton.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model/FzfMouseEvent.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfInternalActionNames.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading/SqlNesting.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/FakeRecordWriters.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary/CsvpyTool.cs, Original/Csvkit/Snip.Csvkit.Csvsort.UnitLibrary/CsvsortTool.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Registry/FzfActionResult.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-870 — Correct the documents and comments that no longer say what Snip does

## Goal

Eleven places in ADRs, project documents and doc comments say what the code does now.

## Context

BL-677 wrote `GduSharedExtentsDifferentialTests`; its row `temporary` of `ExclusiveSize_SharedExtents_IsWhatTheFileSystemSays` runs on macOS without gdu and checks `snip disk` against what APFS should answer: a whole clone shares everything, a file alone or whose original is deleted owns everything. When it was finished, macOS runners were so short that no job had run it. The run can be green with failed tests, so read the job's log: `gh api --allow-escape-sequences repos/{owner}/{repo}/actions/jobs/<id>/logs`. A passed test is not named there, a skipped or failed one is. The comparison with gdu itself needs BL-869.

BL-346, BL-437, BL-444, BL-507, BL-530 and BL-599 were each one small correction of a document or comment, and were merged into this task on 2026-12-24 (BL-928). Their files are in `Done` and hold the details. No behaviour changes. BL-488, BL-551, BL-566 and BL-611 were closed that day without being built, and each left a comment that is out of date. What is left:
- `PrivateSizeReader` (Snip.Gdu.Scanner) says that no Mac has run it: this task's own remainder, see Notes.
- The index of the ADRs has a row for an ADR-0044 about gdu's listing whose file was never committed (BL-346).
- `FzfMouseButton.Middle`, `FzfMouseEvent.IsDoubleClick` and `FzfInternalActionNames.Click` describe mouse handling that differs from fzf's and from the code (BL-437).
- `Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md` does not describe the `Preview` folder (BL-444).
- ADR-0176 lists `-r` with a group other than `$0` among the options `snip search` refuses (BL-507).
- ADR-0189 says that `snip data` does not reach the box format and fixed-width input (BL-530).
- ADR-0131 says that `JqHalt` carries the exit code, and gives the rule without `-e` alone (BL-599).
- The summary of `SqlNesting` (Snip.Csvkit.Sqlite) says that the Sql library has no limit of its own; it limits nesting itself since ADR-0178 (BL-488).
- The comment above `JsonText` in the test fake `FakeRecordWriters` says that Snip.Miller.Formats leaves a map or array in a non-JSON format to the host; its writers do it since BL-397 (BL-551).
- The summaries of `AsPythonException` in `CsvpyTool` and `CsvsortTool` say that the handler would otherwise print the .NET name; it names the exception as Python does since BL-259 (BL-566).
- `FzfActionResult.Stop` says that fzf skips the `change`, `backward-eof` and `multi` events of the round; fzf runs the first action of each after an action that ends the finder (BL-611).

## Acceptance criteria

- [x] `PrivateSizeReader` no longer says that no Mac has run it, and ADR-0264 still names what a finished macOS Integration job measured.
- [x] The dangling ADR-0044 row about gdu is replaced by a row for a new ADR that records how `Snip.Gdu.Analysis` selects and orders the listing, citing the code and gdu 6.0.0's measured behaviour, and every link of the index resolves.
- [x] The three doc comments about the mouse state the behaviour given in BL-437, with only comment lines changed.
- [x] `Snip.Fzf.Render.UnitLibrary/CLAUDE.md` has a `## Preview` section that states each point of BL-444 as the code has it, in at most 8,192 characters for the file.
- [x] The refused options ADR-0176 lists are those in `RipgrepUnportedOptions`.
- [x] ADR-0189 says that `snip data` reaches the readers and writers through the format catalogues (BL-519), and that `join`'s left file takes the main fixed-width flags as well as its own.
- [x] ADR-0131 has a dated amendment that names `JqHalt.Code` and gives the exit code rule with and without `-e`.
- [x] The comments named above from BL-488, BL-551, BL-566 and BL-611 say what the code, or fzf 0.76.0, does, with only comment lines changed.
- [x] `dotnet build` is clean.

## Notes

- 2026-12-24: a macOS job has run it: Integration run 51571478506 at 73a6a00a, job 159391009594. The Gdu project had 0 failed, 1 passed and 316 skipped of 317. The log names the rows `xfs` and `btrfs` of `ExclusiveSize_SharedExtents_IsWhatTheFileSystemSays` as skipped and does not name `temporary`, so the one that passed should be that row. The log does not name passed tests: confirm it by counting the skipped names.
- 2026-12-24: confirmed. The log of run 51605342217 (job 159531579717) names `ExclusiveSize_SharedExtents_IsWhatTheFileSystemSays ("temporary")` as passed, and ADR-0264 says so. What is left is the remark in `PrivateSizeReader`.
- 2026-12-26: read both macOS logs again. Job 159531579717 names only the row `temporary` of `ExclusiveSize_SharedExtents_MatchesGdu` and
  of `ExclusiveSize_SharedExtents_IsWhatTheFileSystemSays` as passed, and `xfs` and `btrfs` as skipped. GitHub gives the job as a success, though
  6 of the 369 Gdu tests failed in it, for other reasons (BL-166, BL-906). ADR-0264 needed no change.
- `RipgrepUnportedOptions` was deleted by BL-485 (ADR-0352) with its last entry, so ADR-0176 now lists no refused option. `snip search` ran each
  option it used to list with exit 0 and no refusal. The text of `snip search --ai-help` still says that rg's own help names options not ported
  here; it is output, so it was left alone.
- The gdu listing has ADR-0460 (0454 to 0459 belong to other lanes). `snip disk` gave the pinned gdu's bytes for 13 command lines behind its table.
  One of them ran past a 20 second limit on the first start of a new build, and then matched ten times out of ten in about a second.
- Three more index rows led to no file (0155, 0157 and 0189): left over from ADRs renumbered to 0161, 0163 and 0195, which have rows. Removed.
- `touches` widened to the CLAUDE.md of Snip.Gdu.Analysis, which cited ADR-0044, and of Snip.Csvkit.Sqlite, which gave the old reason for `SqlNesting`.
  No task in Doing named them.
- Other sentences of the Render CLAUDE.md were shortened to make room for `## Preview`.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 89e4dafc db944ce7 fc0373d5 056a9c42 22882159 793ea950 d1042f81 8b09a750 42b24d12.
- 2026-12-26: Doing -> Done. The eleven places say what Snip does now, and every link of the ADR index resolves
