---
id: BL-900
title: Support the PCRE2 features snip search -P still refuses
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0034-snip-search-reads-pcre2-patterns-with-dotnets-regex.md]
requirement: none
created: 2026-12-24
completed:
---
# BL-900 — Support the PCRE2 features snip search -P still refuses

## Goal

`snip search -P` searches for the patterns rg 16.0.0 takes and snip still refuses, where .NET can be made to match the same.

## Context

Found in BL-506. ADR-0034's consequences list what is refused: `\X` and `\C`, recursion and calls of a group, `(*ACCEPT)`, `(*COMMIT)`, `(*PRUNE)`, `(*SKIP)`, `(*THEN)`, script runs, non-atomic look-around, `(?[...])`, conditions on a version or on recursion, callouts in conditions, the options `J`, `a` and `r`, some look-behinds of several lengths, and more than 3,000 classes. `(?a)`, `(?J)`, `\X` and a call of a group that is not recursive look possible with .NET; recursion and the control verbs need a matcher of our own.

## Acceptance criteria

- [ ] Each construct in Context either gives rg 16.0.0's output in a unit test, or ADR-0034 says why it stays refused.
- [ ] The `search: -P refuses` line of KnownDifferences.txt says what remains.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 5c65305f b85b820e af55b009.
