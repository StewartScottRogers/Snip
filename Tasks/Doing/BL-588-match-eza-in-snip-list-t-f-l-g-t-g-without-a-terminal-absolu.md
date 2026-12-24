---
id: BL-588
title: Match eza in snip list -T -f, -l -G -T, -G without a terminal, --absolute=follow below a link and -d of a drive
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-588 — Match eza in snip list -T -f, -l -G -T, -G without a terminal, --absolute=follow below a link and -d of a drive

## Goal

Five smaller differences between snip list and eza 0.23.5 are closed.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found in BL-289 (Linux unless noted), none of them caused by its options:

- `-T -f DIR`: eza prints nothing; snip prints the tree of files.
- `-l -G -T -w 200 FILE`: eza leaves two spaces before the name; snip one.
- `-G DIR` with output that is not a terminal: eza prints a grid (`b  dir  dl`); snip one name per line.
- `--absolute=follow -1 LINK`, where LINK leads to a directory: eza prints the entries under the directory's real path (`/k/dir/1`); snip under the link's (`/k/dl/1`).
- Windows, `-d C:\`: eza prints `\`; snip `C:`.

## Acceptance criteria

- [ ] Each of the five is measured again and pinned by a unit test to eza's output.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f4cd0cab 31b25e62.
