---
id: BL-395
title: Run the negated-number-literal differential case once BL-309 lands
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-222, BL-309]
touches: [Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-395 — Run the negated-number-literal differential case once BL-309 lands

## Goal

The differential case `NegatedNumberLiterals_KeepTheirDigits_MatchesJq` runs and passes against jq-1.8.2.

## Context

Found by BL-222: with input `[1, 1.0, 1.10, 100000000000000000001, 1e1000]`, `jq -c '., map(-.), [-0, -1.10, -1e1000]'` keeps each literal's digits under negation (`-1.0`, `-1.10`, `-100000000000000000001`, `-1E+1000`) and prints the program literal `-0` as `0`, where snip prints computed doubles (`-1`, `-1.1`, `-1e+20`, `-1.7976931348623157e+308`, `-0`). The fix is BL-309's (jv_number_negate, the `-0` literal); this task removes the case's `[Ignore]` in Conformance/Jq once that lands, and files a new task if any byte still differs.

## Acceptance criteria

- [x] `NegatedNumberLiterals_KeepTheirDigits_MatchesJq` in Conformance/Jq/Snip.Conformance.Jq.IntegrationTests has no `[Ignore]` and passes against jq-1.8.2.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- On Windows against jq-1.8.2 the case passes, and so does the whole project (233 passed, 2 other cases still ignored). No byte differs, so no task was filed.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 729c42fc afa6a2f6.
- 2026-12-21: Doing -> Done. the negated-number-literal differential case runs and matches jq-1.8.2
