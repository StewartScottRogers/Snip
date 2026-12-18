---
id: BL-162
title: Accept fzf --algo=v1|v2 in Snip.Fzf.Options and map it in filter mode
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-079]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptions.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionSetters.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfOptionsParserTests.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-162 — Accept fzf --algo=v1|v2 in Snip.Fzf.Options and map it in filter mode

## Goal

snip fuzzy -f main --algo=v1 behaves as fzf 0.76.0 does, instead of failing with "unknown option: --algo".

## Context

Found in BL-079: the pinned fzf accepts `--algo=v1` (exit 0) while Snip.Fzf.Options reports it unknown (exit 2). FzfQuerySettings.FuzzyAlgorithm (Snip.Fzf.Query) already has V1 and V2; FzfFilterMode.QuerySettings maps the options to it. Measure fzf's error text for a bad value and a missing value.

## Acceptance criteria

- [ ] `--algo=v1` and `--algo=v2` parse; a bad value prints fzf's message and exits 2, as measured.
- [ ] FzfFilterMode.QuerySettings maps the algorithm, covered by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary,Snip.Fzf.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 288bb2ac f32f1f20 2cfb5cfd.
