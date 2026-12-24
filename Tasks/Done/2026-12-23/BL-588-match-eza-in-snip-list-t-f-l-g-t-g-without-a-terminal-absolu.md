---
id: BL-588
title: Match eza in snip list -T -f, -l -G -T, -G without a terminal, --absolute=follow below a link and -d of a drive
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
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

- [x] Each of the five is measured again and pinned by a unit test to eza's output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

- All five measured again on 2026-12-23 against eza 0.23.5, on Linux x86_64 in a container (the musl release) and on Windows x64. The rules are in ADR-0332.
- `--absolute=follow` below a link already matched eza on both platforms before this task changed anything; it is pinned now, through a link to a link and through loops too.
- `-l -G` wins over `-T` in eza altogether, so a directory is listed, not drawn as a tree; the two spaces were only the sign of it.
- The rule for a drive also covers its entries (`C:\\Windows`) and shares. `EzaPathTextTests` had pinned one separator for `C:\x`; the binary prints two, so that row changed.
- `touches` widened with the differential tests, which got a case for each of the five, and with the ADR; no other task in Doing named them. Nothing in Snip.Eza.Tree had to change.
- Found and filed, not done here: what `-R -f` and `-f --no-symlinks` keep, and four rarer differences (`-aa` of a link, `-l -G` FILE order, a header without rows, `--absolute` path forms).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f4cd0cab 31b25e62.
- 2026-12-23: Doing -> Done. snip list matches eza 0.23.5 for -T -f, -l -G -T, -G without a terminal and -d of a drive; --absolute=follow below a link already did and is pinned.
