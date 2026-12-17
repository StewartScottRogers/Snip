---
id: BL-076
title: Port fzf's options for filter mode into Snip.Fzf.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary, Original/Fzf/Snip.Fzf.Options.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-076 — Port fzf's options for filter mode into Snip.Fzf.Options

## Goal

Snip.Fzf.Options parses fzf 0.76.0's command line and FZF_DEFAULT_OPTS / FZF_DEFAULT_OPTS_FILE into an options record, with fzf's exact error messages and exit code 2.

## Context

fzf is MIT (Documentation/Product/Upstreams/Fzf.md, BL-020), so its Go source at tag v0.76.0 may be read and translated; the pinned fzf 0.76.0 binary decides the right answer (ADR-0002). BCL only. Translate src/options.go. Fzf.md lists every option and marks the headless ones (search, input/output, scripting, --tac, -m, --header-lines, help); the interactive ones are parsed and validated as fzf does but have no effect under --filter: measure each against the binary before pinning. Errors are one stderr line without a prefix (unknown option: --nope; invalid sort criterion: bogus; invalid format: abc; invalid scoring scheme: bad (expected: default|path|history)); from FZF_DEFAULT_OPTS they gain the prefix $FZF_DEFAULT_OPTS: . SnipInvocation has no environment seam: take the variable lookup and file reader as injected functions in this library, never Environment directly in a unit, and do not change Snip.Command.Abstractions here. +x, +i, +s are fzf's negating short forms; -n/--nth, --with-nth, --accept-nth take field index expressions (N, -N, BEGIN..END).

## Acceptance criteria

- [ ] Every option in fzf 0.76.0's --help is recognised, long and short forms, with fzf's value syntax; an unknown option prints unknown option: <opt> and maps to exit 2.
- [ ] The headless options (Fzf.md, Options table, Headless yes) land in typed fields: query/filter, exact, extended, case mode, scheme, nth, with-nth, accept-nth, delimiter, sort, tiebreak list, literal, tail, disabled, read0, print0, ansi, print-query, select-1, exit-0, expect, tac, multi, header-lines.
- [ ] FZF_DEFAULT_OPTS and FZF_DEFAULT_OPTS_FILE are read before the command line through injected seams, with the $FZF_DEFAULT_OPTS: error prefix; each error message in Fzf.md's Errors table is pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: a65b4fb2 be05764c 31557f65 0908397c.
