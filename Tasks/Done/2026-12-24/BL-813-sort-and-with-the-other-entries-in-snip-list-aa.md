---
id: BL-813
title: Sort . and .. with the other entries in snip list -aa
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListingWriter.cs, Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-813 — Sort . and .. with the other entries in snip list -aa

## Goal

`snip list -aa` sorts `.` and `..` with the directory's other entries, as eza does, instead of always putting them first, or last with `-r`.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found while measuring BL-644, on Linux and Windows. eza gives the sort `.` and `..` ahead of the directory's own entries and sorts them as directories with their own size and times: `-s none -r` keeps them first (snip puts them last), `-s size` puts them after the files, `-s date` places them by time, and `--group-directories-last` puts them with the directories at the end. `EzaListingWriter.SectionRows` adds them after the sort. ADR-0057 has the sort rules.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the place of . and .. differs, and only with -aa beside another option. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Differential cases on one shared tree match eza for `-1 -aa` with `-s none`, `size`, `date`, `age`, `ext` and `type`, each with and without `-r`, and with `--group-directories-first` and `--group-directories-last`.
- A unit test pins where `.` and `..` stand with `-s none -r` and with `-s size`.
- dotnet build is clean, the fast tests are green, and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the place of . and .. differs, and only with -aa beside another option.
