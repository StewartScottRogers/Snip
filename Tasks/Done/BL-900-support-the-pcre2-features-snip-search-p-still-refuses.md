---
id: BL-900
title: Support the PCRE2 features snip search -P still refuses
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md, Documentation/Planning/Decisions/ADR-0536-snip-search-p-backtracks-through-a-pattern-itself-when-dotnet-cannot-match-it-as-pcre2-does.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-900 — Support the PCRE2 features snip search -P still refuses

## Goal

`snip search -P` searches for the patterns rg 16.0.0 takes and snip still refuses, where .NET can be made to match the same.

## Context

Found in BL-506. ADR-0034's consequences list what is refused: `\X` and `\C`, recursion and calls of a group, `(*ACCEPT)`, `(*COMMIT)`, `(*PRUNE)`, `(*SKIP)`, `(*THEN)`, script runs, non-atomic look-around, `(?[...])`, conditions on a version or on recursion, callouts in conditions, the options `J`, `a` and `r`, some look-behinds of several lengths, and more than 3,000 classes. `(?a)`, `(?J)`, `\X` and a call of a group that is not recursive look possible with .NET; recursion and the control verbs need a matcher of our own.

## Acceptance criteria

- [x] Each construct in Context either gives rg 16.0.0's output in a unit test, or ADR-0034 says why it stays refused.
- [x] The `search: -P refuses` line of KnownDifferences.txt says what remains.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- `touches` widened to ADR-0536, which the matcher that backtracks needs, and the ADR index's row for it (a union list). No task in Doing named either.
- Now as rg: recursion and calls, the verbs, non-atomic look-around, conditions on a version or recursion, callouts in conditions and the
  look-behinds of several lengths (ADR-0536). `\X`, `\C`, script runs, `(?[...])`, `J`, `a`, `r` and more than 3,000 classes stay refused:
  ADR-0034 says why, and BL-994 is for all but the classes.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 5c65305f b85b820e af55b009.
- 2026-12-27: Doing -> Done. snip search -P now takes recursion and calls, the backtracking verbs, non-atomic look-around, version and recursion conditions and variable look-behinds as rg does; BL-994 has what is left.
