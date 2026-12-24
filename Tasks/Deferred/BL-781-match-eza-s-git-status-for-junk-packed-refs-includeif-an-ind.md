---
id: BL-781
title: Match eza's git status for junk packed-refs, includeIf, an index path starting with a slash and case-only name pairs
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Git.UnitLibrary, Original/Eza/Snip.Eza.Git.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-781 — Match eza's git status for junk packed-refs, includeIf, an index path starting with a slash and case-only name pairs

## Goal

snip list gives eza 0.23.5's git columns for the rare repository states BL-571 left different.

## Context

eza is EUPL-1.2: never read its source; measure the pinned binary. ADR-0326 has the rules and bounds. Seen in BL-571 on Linux:
- Junk in packed-refs: --git-repos shows `+ -` in eza and `- -` in snip.
- An index path that starts with `/`: eza lists the repository's statuses; snip takes the index as damaged.
- core.ignorecase on, on a disk that tells case apart, with names side by side that differ only in case: many statuses differ.
- `includeIf` in a git configuration is not read by snip; what eza does with it was not measured.

## Acceptance criteria

- [ ] Each state above is measured on the pinned eza, and snip gives the same answer or ADR-0326 says why not.
- [ ] Unit tests in Snip.Eza.Git.UnitTests pin each case that changes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
