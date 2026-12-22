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
completed: 2026-12-18
---
# BL-162 — Accept fzf --algo=v1|v2 in Snip.Fzf.Options and map it in filter mode

## Goal

snip fuzzy -f main --algo=v1 behaves as fzf 0.76.0 does, instead of failing with "unknown option: --algo".

## Context

Found in BL-079: the pinned fzf accepts `--algo=v1` (exit 0) while Snip.Fzf.Options reports it unknown (exit 2). FzfQuerySettings.FuzzyAlgorithm (Snip.Fzf.Query) already has V1 and V2; FzfFilterMode.QuerySettings maps the options to it. Measure fzf's error text for a bad value and a missing value.

## Acceptance criteria

- [x] `--algo=v1` and `--algo=v2` parse; a bad value prints fzf's message and exits 2, as measured.
- [x] FzfFilterMode.QuerySettings maps the algorithm, covered by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary,Snip.Fzf.UnitLibrary passes every gate.

## Notes

- Measured fzf 0.76.0 (2026-12-18): `--algo=v1`/`--algo=v2` exit 0; names are case-sensitive, so `--algo=V1`,
  `--algo=v3`, `--algo=` and `--algo -f main` print `invalid algorithm (expected: v1 or v2)`, exit 2; a bare
  `--algo` prints `algorithm required (v1|v2)`, exit 2; the last `--algo` wins. With input
  `xaxbxcxxabc`, `xaxxbcx`, `xxaxbcxxx` and `-f abc`, v1 orders them `xxaxbcxxx`, `xaxxbcx`, `xaxbxcxxabc`
  and v2 puts `xaxbxcxxabc` first; `snip fuzzy` now matches all of these byte for byte.
- Outside the listed touches (no task in Doing names either): a new public enum
  `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfAlgorithm.cs` (the Options library does not reference
  Snip.Fzf.Query, so it carries its own enum, as `FzfScheme` does), and one `--algo` line in
  `Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs` so `--ai-help` keeps pace.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 288bb2ac f32f1f20 2cfb5cfd.
- 2026-12-18: Doing -> Done. snip fuzzy -f QUERY --algo=v1|v2 parses, ranks and errors as fzf 0.76.0 does
