---
id: BL-491
title: Leave out an empty match at the end of a file's last line without a line feed in snip search
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Searching/LineCollector.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-491 — Leave out an empty match at the end of a file's last line without a line feed in snip search

## Goal

On the last line of a file, when it has no line feed, `snip search` leaves out an empty match at the end of the line, as rg 16.0.0 does.

## Context

Found in BL-067, measured on rg 16.0.0 (Windows) on a file holding `end` with no line feed: `-o ""` prints three empty lines (snip four), `--count-matches ""` prints 3 (snip 4), `-r X ""` prints `XeXnXd` (snip `XeXnXdX`), `-r X "\b"` prints `Xend` (snip `XendX`), and `-o "$"` and `-r X "$"` print `end`, because the line has no match left. `--vimgrep`, `--json`, `--stats` and `-P` differ in the same way. With the line feed both programs agree. rg stops at a match that starts at or after the end of the range it searches, and that range includes the line feed when there is one. `LineCollector.FindMatches` in Snip.Ripgrep is where the matches of a line are listed.

## Acceptance criteria

- [x] Each command line in Context gives rg 16.0.0's bytes in a unit test, with and without the final line feed.
- [x] The case tagged BL-491 in RipgrepKnownDifferenceTests passes and is moved to RipgrepOptionDifferentialTests, and its line in KnownDifferences.txt is removed.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-23: Deferred -> Backlog. Closed by BL-479's shared match finder.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d86d3562 280bf90e db405df1.
- 2026-12-23: Doing -> Done. Closed by BL-479: every command line in Context is a unit test measured on rg 16.0.0, the differential case moved and passes, and the libraries meet the gates.
