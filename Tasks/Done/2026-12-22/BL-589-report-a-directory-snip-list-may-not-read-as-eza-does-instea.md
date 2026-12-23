---
id: BL-589
title: Report a directory snip list may not read as eza does instead of ending in an exception
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/Listing, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/EzaHost.cs, Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.Git.UnitLibrary/Status/GitRepositoryStatus.cs, Original/Eza/Snip.Eza.Git.UnitTests/Status/GitRepositoryStatusDirectoryTests.cs, Documentation/Planning/Decisions/ADR-0225-snip-list-goes-on-past-a-directory-or-entry-it-cannot-read-as-eza-does.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-589 — Report a directory snip list may not read as eza does instead of ending in an exception

## Goal

`snip list`, `-R` and `-T` over a directory the user may not read print what eza 0.23.5 prints and exit 0.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found in BL-289 on Linux as a user who may not read `un`: snip ends in an unhandled UnauthorizedAccessException from FileSystemDirectorySource.ReadEntries (exit 134).
eza prints, for `eza -1 un`: `Permission denied: un - code: 13`, an empty line, `Skipped 1 directories due to permission denied: ` (a space at its end) and `  un`, exit 0. `-R` prints the same block below the heading, with `./un`. A tree draws a child `<Permission denied (os error 13)>`, also below attributes under `-@`, exit 0. Which stream each line goes to, and the Windows answer, are not yet measured.

## Acceptance criteria

- [x] The one-line, `-R` and `-T` answers for an unreadable directory are pinned by unit tests through a failing directory source, on the stream eza uses.
- [x] snip list no longer throws when a directory below its argument cannot be read.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

- `touches` widened: `EzaHost.cs` holds the seam a failing directory source is injected through; `GitRepositoryStatus.cs` let the
  same exception out of `--git` and `--git-ignore` (no other task in Doing named either); the ADR and the layout notes.
- Streams, measured on eza 0.23.5 on Linux and Windows: the listing and `-R` lines all go to standard error, the tree's line to
  standard output. Windows prints the same listing lines, code 13 included, and `<Access is denied. (os error 5)>` in a tree.
- Other escapes found and closed: a directory or entry deleted during the listing, an I/O error, a directory that may be read
  but not searched, `--icons` and `--git` over an unreadable directory (ADR-0225).

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 37dcd213 8f72c4d2 31b25e62.
- 2026-12-22: Doing -> Done. snip list goes on past a directory or entry it cannot read and reports it as eza 0.23.5 does, exit 0
