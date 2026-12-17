---
id: BL-047
title: snip find prints fd's own text for an invalid regex pattern
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-010]
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-047 — snip find prints fd's own text for an invalid regex pattern

## Goal

An invalid regex pattern makes `snip find` print fd 10.5.2's own error text (`[fd error]: regex parse error:` with the pattern, a caret, the reason and fd's Note), not .NET's message.

## Context

BL-010's `FdSearch.RunAsync` writes `[fd error]: ` plus the FormatException message, exit 1 (ADR-0024). Measure fd's text for each regex error kind before pinning it; any kind kept different goes in KnownDifferences.txt.

## Acceptance criteria

- [ ] `snip find '('` prints fd 10.5.2's bytes on stderr and exits 1, checked against the pinned binary.
- [ ] A focused unit test pins the text; Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2867f613 f374a641.
