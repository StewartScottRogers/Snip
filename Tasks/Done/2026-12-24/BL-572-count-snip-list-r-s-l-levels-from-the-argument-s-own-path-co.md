---
id: BL-572
title: Count snip list -R's -L levels from the argument's own path components as eza does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Tree.UnitLibrary/EzaRecursionWalker.cs, Original/Eza/Snip.Eza.Tree.UnitTests/EzaRecursionWalkerTests.cs, Original/Eza/Snip.Eza.Tree.UnitTests/FileSystemDirectorySourceTests.cs, Original/Eza/Snip.Eza.Tree.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0074-eza-tree-and-recurse-walk-one-argument-over-a-directory-source.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-572 — Count snip list -R's -L levels from the argument's own path components as eza does

## Goal

snip list -R -L N lists the same directories as eza 0.23.5 when the FILE argument has more than one path component, or is `.`.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read its source; measure the pinned eza 0.23.5 binary. Found in BL-288. EzaRecursionWalker counts depth from the argument (a directory at depth d is listed when d + 2 <= N), which is right only for a one-component argument such as `src`. Measured on Windows: eza lists a directory below the argument when the number of components of its path as listed, `.` not counted, plus one is at most N. Below `.` the first directories appear at -L2, below `deep1` (and `./deep1`, `deep1/`) at -L3, below `deep1/deep2` at -L4 and below `deep1/deep2/a` at -L5. An absolute path's components count too: a directory 12 folders down showed none at -L9. Measure how its drive or root counts, and `..`, and check -R -L on Linux.

## Acceptance criteria

- [x] Unit tests in EzaRecursionWalkerTests pin the measured cases above, an absolute path and `..` included.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Tree.UnitLibrary passes every gate.

## Notes

- Widened `touches` with the differential tests, both CLAUDE.md files and ADR-0074, whose level rule was wrong; no task in Doing names them. Also
  FileSystemDirectorySourceTests: Recurse_OverATemporaryDirectory_MatchesEza expected an absolute argument's directories at -L 3, which eza does not list;
  it now passes the level eza needs for that path and expects the same output.
- Measured on Windows and on the Linux musl release: a drive, a share, the root and each `..` count one component; `.` and repeated or trailing separators
  count none. `C:\` is two, `C:` and `/` one, `\\server\share` two with or without a separator after it, `\\?\C:\` two.
  Each of several arguments counts its own components, and `-T -L` (also with `-R`) counts from the argument alone.
- Left as found, both rare: `\\?\UNC\server\share` with nothing after it is one component for eza and two for Snip, and
  `\\.\UNC\server\share\` is four for eza and two for Snip.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Snippy met it while writing recipes for the book, so it matters more than was thought
- 2026-12-24: Backlog -> Doing. Criteria at claim: 1d6be807 87895adc.
- 2026-12-24: Doing -> Done. snip list -R -L counts the argument's own path components, as eza 0.23.5 does on Windows and Linux
