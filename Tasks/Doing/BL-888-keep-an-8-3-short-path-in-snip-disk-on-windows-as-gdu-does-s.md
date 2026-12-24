---
id: BL-888
title: Keep an 8.3 short path in snip disk on Windows as gdu does, so that ignore patterns match
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-888 — Keep an 8.3 short path in snip disk on Windows as gdu does, so that ignore patterns match

## Goal

On Windows `snip disk` keeps an 8.3 short path as gdu 6.0.0 does: in the paths it prints, and in the paths `-I`, `-X` and `-i` are compared with.

## Context

Reported by Snippy for 0.1.0-preview.2 (GitHub's Windows runners work in a folder with a short name) and seen again at 7997badd beside the pinned gdu. A folder `shop` holds `src` and `target`, and the current folder is reached by its 8.3 path:

| Command | gdu 6.0.0 | snip |
|---|---|---|
| `-npa -I ".*/target" --depth 2 shop` | leaves `target` out, prints short paths | lists and counts `target`, prints long paths, exit 0 |
| `-npa -i <short path>\shop\target --depth 2 shop` | leaves `target` out | lists and counts it |
| `-npa -i <long path>\shop\target --depth 2 shop` | lists and counts it | leaves it out |

In the long path both agree. Likely cause, from reading: .NET's `Path.GetFullPath` turns a short name into the long one, Go's `filepath.Abs` does not, and the scanner compares the filters with a path made the other way (`Filters/GoPathTwin.cs`). `SystemScanFileSystem.GetFullPath` is where a path is made absolute.

## Acceptance criteria

- [ ] A differential test on Windows compares the three rows above, and a short path given as the argument, with gdu: standard output, standard error and exit code. It ends Inconclusive where the disk makes no short names.
- [ ] `-X`, a config file's ignore settings, `-o` with `-f`, `--db`, a link's target and the terminal UI's delete are checked with a short path; each difference is fixed or has a task.
- [ ] Notes list the other commands of snip that make a path absolute with `Path.GetFullPath` where their upstream keeps the short name (fd's `-a`, for one), each measured, with a task for each real difference.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 280ac6e3 0aad568c 04d0d2e2 8374a2f7.
