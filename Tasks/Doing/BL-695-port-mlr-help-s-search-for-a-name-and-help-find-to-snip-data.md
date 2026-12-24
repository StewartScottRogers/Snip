---
id: BL-695
title: Port mlr help's search for a name and help find to snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-698]
touches: [Original/Miller/Snip.Miller.Help.UnitLibrary, Original/Miller/Snip.Miller.Help.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpTopics.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHelpDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-695 — Port mlr help's search for a name and help find to snip data

## Goal

snip data help <any name> and help find <text> search flags, verbs, functions and keywords as mlr 6.24.0 does.

## Context

Both answer not yet ported, exit 2, since BL-425 (ADR-0269). They search the flags too, so BL-698 comes first. Upstream: `helpByExactSearch` and `helpByApproximateSearch` in `pkg/terminals/help/entry.go` at v6.24.0.

Measured: `help sec2gmt` prints the verb's usage and then the function's. `help nosuch` prints `No help found for "nosuch". Please try 'mlr help find nosuch' for approximate match.` and `See also 'mlr help topics'.`, exit 0. `help find` alone prints `mlr help find: need one or more things to search for.`, exit 1, on standard output. The search order is flags, verbs, functions, keywords, for each word given.

## Acceptance criteria

- [ ] help sec2gmt, help nosuch, help -f, help find, help find sec2gmtd and help find nosuch match mlr 6.24.0 in MillerHelpDifferentialTests.
- [ ] A search that reaches an unported verb or flag prints what comes before it, then answers that it is not yet ported, exit 2, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Help.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0094eff6 058263ad 84305944.
