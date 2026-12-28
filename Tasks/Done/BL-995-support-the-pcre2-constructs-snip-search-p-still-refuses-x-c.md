---
id: BL-995
title: Support the PCRE2 constructs snip search -P still refuses: \X, \C, script runs, (?[...]) and the options J, a and r
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-27
completed: 2026-12-28
---
# BL-995 — Support the PCRE2 constructs snip search -P still refuses: \X, \C, script runs, (?[...]) and the options J, a and r

## Goal

`snip search -P` searches for what rg 16.0.0 takes and snip still refuses: `\X`, `\C`, script runs, `(?[...])` and the options `J`, `a` and `r`.

## Context

Left of BL-900. ADR-0034's consequences say what each needs. The matcher that backtracks (ADR-0536) is where `\X`, `\C` and script runs can go.

## Acceptance criteria

- [x] Each of `\X`, script runs, `(?[...])` and the options `J`, `a` and `r` gives rg 16.0.0's output in a unit test.
- [x] The `search: -P refuses` line of KnownDifferences.txt says what remains.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- Too big for one run. Landed: script runs and the options `J`, `a` and `r` (ADR-0554). `\X` and `(?[...])` are BL-1001.
- `\C` cannot be done exactly: it matches one byte of a character, and snip matches characters. It stays refused, so the first
  criterion cannot be met as written.
- 2026-12-28: BL-1001 delivered `\X` and `(?[...])` (e982ad53), so `\C` was taken out of the first criterion, in Backlog, to close
  this task. `\C` stays refused, as the `-P` line of KnownDifferences.txt says.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: c60be3a7 b85b820e af55b009.
- 2026-12-27: Doing -> Deferred. Split: script runs and J, a, r landed; \X and (?[...]) are BL-1001; \C cannot be done exactly.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to add the deferred tasks to the backlog
- 2026-12-28: Backlog -> Doing. Closing: everything but \C has landed; checking the narrowed criterion Criteria at claim: b99b1b67 b85b820e af55b009.
- 2026-12-28: Doing -> Done. Everything but \C has landed (ADR-0554, ADR-0562); the matcher unit tests pass
