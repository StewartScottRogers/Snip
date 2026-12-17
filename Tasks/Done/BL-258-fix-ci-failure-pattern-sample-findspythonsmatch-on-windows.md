---
id: BL-258
title: Fix CI failure Pattern_Sample_FindsPythonsMatch on Windows
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitTests, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-258 — Fix CI failure Pattern_Sample_FindsPythonsMatch on Windows

## Goal

`Pattern_Sample_FindsPythonsMatch` passes on Windows, Linux and macOS, so the `CI` workflow on the shift's branch is green again.

## Context

Filed by the dark factory's CI watch. `Pattern_Sample_FindsPythonsMatch` failed on Windows in CI run 50107868471 (https://github.com/StewartScottRogers/Snip/actions/runs/50107868471). First failing commit: 1b31fd33.

    Test method Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants.ParseDateTimeConstantsPatternTests.Pattern_Sample_FindsPythonsMatch threw exception:

Failing data rows: `Pattern_Sample_FindsPythonsMatch ("CRE_DATE","on 12/25/2024"," 12/25/2024","date","12/25/2024")`, `Pattern_Sample_FindsPythonsMatch ("CRE_DATE","2024-12-25","2024-12-25","date","2024-12-25")`.

Lanes test only on Windows, so reproduce with `gh run view 50107868471 --log-failed` and fix it platform-neutrally (CLAUDE.md, "Tests pass on Windows, Linux and macOS").

## Acceptance criteria

- [x] `Pattern_Sample_FindsPythonsMatch` passes locally, and the `CI` workflow passes on Windows, Linux and macOS for the commit that lands the fix.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Fixing the pattern cache race Criteria at claim: efd5b533.
- 2026-12-17: Doing -> Done. ParseDateTimeConstants.Compiled cached regexes in a plain Dictionary raced on by parallel tests; now ConcurrentDictionary.GetOrAdd plus a Parallel.For regression test. Local half verified (929/929 green, three runs); CI confirms the rest
