---
id: BL-802
title: Print . and .. of a link, --absolute paths, -l -G FILE order and a bare header as eza does in snip list
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Render.UnitLibrary/Long, Original/Eza/Snip.Eza.Render.UnitTests/Long]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-802 — Print . and .. of a link, --absolute paths, -l -G FILE order and a bare header as eza does in snip list

## Goal

Four rare differences between `snip list` and eza 0.23.5, found while delivering BL-588, are closed.

## Context

eza is EUPL-1.2: never read its source; measure the pinned binary. Measured on Linux in a container, but for the last (Windows and Linux):

- `-aa LINK` with `--absolute=follow` or `--hyperlink=always`, where `dl` leads to `dir` in `/k`: eza prints the `.` entry as `. -> dir` for
  `dl`, `/k/. -> dir` for `./dl` and `/k/dl`, and `/k/dir` for `dl/`, as if it were a broken link; snip `/k/dir -> dir`. For a link whose
  target is `.` or `..` the `..` entry is the parent of the directory it leads to (`/`), where snip prints the link's parent (`/k`).
  Under `-X` eza still shows the arrow after `.`.
- `-l -G -w 100 c a b`: eza prints FILEs that are not listed by their contents in the order given, whatever `-s`, `-r` and
  `--group-directories-first` say; snip sorts them. With no known width, or with `EZA_GRID_ROWS` not reached, eza sorts them too.
- `-l -T --header -f DIR`: eza prints the header with no rows below it; snip prints nothing. `-l --header` of an empty directory prints none.
- `--absolute -d dir/`: eza prints `/k/dir`, snip `/k/dir/`. On Windows also `C:` (eza `C:`, snip `C:\`), `C:Windows` (eza as given),
  a share `\\server\share` (eza `\\server\share\`, and `\\?\UNC\server\share` with `--absolute=follow`), a path that starts with `\\?\` or
  `\\.\` (snip puts a second `\\?\` before it) and `c:\` under `--absolute=follow` (eza `\\?\C:\`).

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only rare combinations and forms of path show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Each of the four is measured again and pinned by a unit test to eza's output.
- `dotnet build` is clean, the fast tests are green and `Measure-CodeQuality.ps1` on every changed library passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only rare combinations and forms of path show it.
