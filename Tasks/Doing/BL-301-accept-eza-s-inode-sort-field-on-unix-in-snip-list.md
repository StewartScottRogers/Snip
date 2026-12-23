---
id: BL-301
title: Accept eza's inode sort field on Unix in snip list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-098]
touches: [Original/Eza/Snip.Eza.Options.UnitLibrary, Original/Eza/Snip.Eza.Options.UnitTests, Original/Eza/Snip.Eza.Sorting.UnitLibrary, Original/Eza/Snip.Eza.Sorting.UnitTests, Conformance/Eza]
requirement: none
created: 2026-12-18
completed:
---
# BL-301 — Accept eza's inode sort field on Unix in snip list

## Goal

On Linux (and wherever entries have inodes) snip list accepts `-s inode`/`--sort=inode` and lists `inode` among the possible values of an invalid `--sort`, as the pinned eza 0.23.5 does.

## Context

eza is EUPL-1.2: never read its source; work from the pinned binary's behaviour (ADR-0002, ADR-0003). Found in BL-098, measured with the eza 0.23.5 x86_64 musl release under WSL on the Eza.md fixture: `eza -1 -s inode .` prints `src`, `a.txt`, `big.bin` and exits 0, where snip exits 2 with `error: invalid value 'inode' for '--sort <FIELD>'`; `eza --sort=bogus .` lists `[possible values: name, Name, .name, .Name, size, ext, Ext, date, age, changed, accessed, created, inode, type, none]`, where snip leaves `inode` out. On Windows eza 0.23.5 leaves `inode` out of that list (snip matches it there). Measure whether Windows eza accepts `-s inode` before deciding the Windows answer. The field is parsed in Snip.Eza.Options and ordered in Snip.Eza.Sorting (SortField.cs, EzaEntrySorter.cs); the entry's inode comes from Snip.Eza.Metadata. Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs runs `InvalidSortField_ListsTheFieldsWithExitTwo_MatchesEza` on Windows only because of this gap; KnownDifferences.txt has a line for it.

## Acceptance criteria

- [ ] Unit tests in Snip.Eza.Options.UnitTests and Snip.Eza.Sorting.UnitTests cover `--sort=inode` and the platform-dependent possible-values list.
- [ ] `InvalidSortField_ListsTheFieldsWithExitTwo_MatchesEza` runs on every platform with eza, plus a `-1 -s inode .` case on Unix, and the KnownDifferences.txt line for inode sorting is removed.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 82fb8237 5351b083 96de3cbe.
