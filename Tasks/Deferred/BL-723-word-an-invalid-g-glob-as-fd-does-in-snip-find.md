---
id: BL-723
title: Word an invalid -g glob as fd does in snip find
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdGlobalIgnoreErrorText.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-723 — Word an invalid -g glob as fd does in snip find

## Goal

`snip find -g '['` prints fd 10.5.2's message for a glob that does not parse.

## Context

Measured on 2026-12-23: fd prints `[fd error]: error parsing glob '[': unclosed character class; missing ']'` and exits 1; `snip find` exits 1 with
`[fd error]: The glob '[' is not valid: UnclosedClass.`, Snip.Globset's own wording, because `FdSearch.DescribeError` has no case for a
`GlobSyntaxException`. `FdGlobalIgnoreErrorText` already words the other faults of a glob.

## Acceptance criteria

- [ ] For each fault a glob can have (`[`, `[z-a]`, `a{`, `a}`, `a\`), `snip find -g` prints what fd 10.5.2 prints and exits 1, in unit tests.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
