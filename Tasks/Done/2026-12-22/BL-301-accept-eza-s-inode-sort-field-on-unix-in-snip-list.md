---
id: BL-301
title: Accept eza's inode sort field on Unix in snip list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-098]
touches: [Original/Eza/Snip.Eza.Options.UnitLibrary, Original/Eza/Snip.Eza.Options.UnitTests, Original/Eza/Snip.Eza.Sorting.UnitLibrary, Original/Eza/Snip.Eza.Sorting.UnitTests, Conformance/Eza, Original/Eza/Snip.Eza.UnitLibrary/EzaCommand.cs, Original/Eza/Snip.Eza.UnitLibrary/EzaHost.cs, Original/Eza/Snip.Eza.UnitLibrary/EzaAiHelp.cs, Original/Eza/Snip.Eza.UnitLibrary/Settings/EzaOptionValues.cs, Original/Eza/Snip.Eza.UnitTests/EzaCommandTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0057-eza-sorting-is-a-stable-sort-and-filter-over-entry-records.md, Documentation/Product/Upstreams/Eza.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-301 — Accept eza's inode sort field on Unix in snip list

## Goal

On Linux (and wherever entries have inodes) snip list accepts `-s inode`/`--sort=inode` and lists `inode` among the possible values of an invalid `--sort`, as the pinned eza 0.23.5 does.

## Context

eza is EUPL-1.2: never read its source; work from the pinned binary's behaviour (ADR-0002, ADR-0003). Found in BL-098, measured with the eza 0.23.5 x86_64 musl release under WSL on the Eza.md fixture: `eza -1 -s inode .` prints `src`, `a.txt`, `big.bin` and exits 0, where snip exits 2 with `error: invalid value 'inode' for '--sort <FIELD>'`; `eza --sort=bogus .` lists `[possible values: name, Name, .name, .Name, size, ext, Ext, date, age, changed, accessed, created, inode, type, none]`, where snip leaves `inode` out. On Windows eza 0.23.5 leaves `inode` out of that list (snip matches it there). Measure whether Windows eza accepts `-s inode` before deciding the Windows answer. The field is parsed in Snip.Eza.Options and ordered in Snip.Eza.Sorting (SortField.cs, EzaEntrySorter.cs); the entry's inode comes from Snip.Eza.Metadata. Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs runs `InvalidSortField_ListsTheFieldsWithExitTwo_MatchesEza` on Windows only because of this gap; KnownDifferences.txt has a line for it.

## Acceptance criteria

- [x] Unit tests in Snip.Eza.Options.UnitTests and Snip.Eza.Sorting.UnitTests cover `--sort=inode` and the platform-dependent possible-values list.
- [x] `InvalidSortField_ListsTheFieldsWithExitTwo_MatchesEza` runs on every platform with eza, plus a `-1 -s inode .` case on Unix, and the KnownDifferences.txt line for inode sorting is removed.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Measured on eza 0.23.5: the Windows build refuses `-s inode` (exit 2, tip `none`); the Linux musl build takes it, lowest first, hard links in directory order also with `-r`. No macOS binary exists, so macOS follows Linux.
- `touches` widened to the command hub files that pass the platform and map the value, their tests, KnownDifferences.txt, `--ai-help`, ADR-0057 and Eza.md; no task in Doing named them, except KnownDifferences.txt, a shared list file.
- The inode differential cases run both programs on one tree, because two fresh copies need not get inodes in the same order.
- On Linux as root three colour cases of EzaDifferentialTests fail on the running user's cell colour, which BL-290 covers.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 82fb8237 5351b083 96de3cbe.
- 2026-12-22: Doing -> Done. snip list takes --sort=inode on Linux and macOS and lists inode among the possible values; Windows refuses it as eza does
