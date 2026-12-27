---
id: BL-801
title: Keep in snip list -R -f and -f --no-symlinks what eza keeps
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Eza/Snip.Eza.Sorting.UnitLibrary, Original/Eza/Snip.Eza.Sorting.UnitTests, Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/Settings/EzaSettingsBuilder.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListingWriter.cs, Original/Eza/Snip.Eza.UnitTests, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0057-eza-sorting-is-a-stable-sort-and-filter-over-entry-records.md, Documentation/Planning/Decisions/ADR-0074-eza-tree-and-recurse-walk-one-argument-over-a-directory-source.md, Documentation/Planning/Decisions/ADR-0443-snip-list-walks-into-directories-that-only-files-does-not-name.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-801 — Keep in snip list -R -f and -f --no-symlinks what eza keeps

## Goal

`snip list -R -f` and `snip list -f --no-symlinks` list and walk what eza 0.23.5 does.

## Context

eza is EUPL-1.2: never read its source; measure the pinned binary. Measured on Linux in a container while delivering BL-588 (ADR-0332),
on a directory `dir` holding the files `1` and `2`, the links `broken`, `fl` (to a file), `sl` and `up` (to directories) and the directory `sub`:

- `-R -f dir`: eza lists `1 2 broken fl sl up`, not `sub`, and then walks into `dir/sub:` and what is below it, listed the same way. snip
  prints `1 2` and walks nowhere. `--show-symlinks`, `--no-symlinks` and `-D` beside `-f` change nothing in eza; `-L`, `-l`, `-G`, `-w`
  and `--follow-symlinks` work as without `-f`.
- `-1 -f --no-symlinks dir`: eza lists everything, `sub` and the links included; snip prints `1 2`.
- In a tree this is done: `EzaSettingsBuilder.Filter` asks for `-D` too, which lists everything.

## Acceptance criteria

- [x] `-R -f` alone and with `-D`, `--show-symlinks`, `--no-symlinks` and `-L 3`, and `-1 -f --no-symlinks`, are measured again and pinned by unit tests to eza's output.
- [x] `dotnet build` is clean, the fast tests are green and `Measure-CodeQuality.ps1` on every changed library passes every gate.

## Notes

- Measured on eza 0.23.5: 2,496 command lines on Linux and 1,344 on Windows (symbolic links and junctions). The rules are in ADR-0443.
- Also fixed, as the same filter decides it: `--show-symlinks --no-symlinks`, with `-D` or without, lists everything, and `-aa` filters `.` and `..`.
- `touches` widened to `EzaListingWriter.cs` (it prints `.` and `..`), the differential test, the ADRs and `KnownDifferences.txt`. No other task in Doing named them.
- Left in `KnownDifferences.txt`: the `.` of an absolute link or a junction under `-aa --show-symlinks` with `-D` or `-f`.

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: a0866b30 6793d93e.
- 2026-12-25: Doing -> Done. snip list -R -f walks into every directory, and -f --no-symlinks and the other kind filter combinations list what eza 0.23.5 lists.
