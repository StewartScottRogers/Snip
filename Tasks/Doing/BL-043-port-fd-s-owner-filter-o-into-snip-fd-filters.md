---
id: BL-043
title: Port fd's owner filter (-o) into Snip.Fd.Filters
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-007]
touches: [Original/Fd/Snip.Fd.Filters.UnitLibrary/OwnerFilter.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/FilterEntry.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/EntryFilter.cs, Original/Fd/Snip.Fd.Filters.UnitTests/OwnerFilterTests.cs, Original/Fd/Snip.Fd.Filters.UnitTests/EntryFilterTests.cs, Original/Fd/Snip.Fd.Filters.UnitTests/FilterEntries.cs]
requirement: none
created: 2026-12-16
completed:
---
# BL-043 — Port fd's owner filter (-o) into Snip.Fd.Filters
## Goal

Snip.Fd.Filters decides fd's `-o`/`--owner` filter (`user`, `:group`, `user:group`, `!` negation) for a walked entry.

## Context

fd 10.5.2's `--owner` is Unix-only; measure it with the pinned release on Linux or macOS before pinning
behaviour. BL-007 built the filter library: add the owner's uid and gid to `FilterEntry`, an
`OwnerFilter`, and one check in `EntryFilter` (ADR-0018). Resolving user and group names needs the
platform's lookup, BCL only.

## Acceptance criteria

- [ ] `-o` values (name, number, `:group`, `user:group`, `!` negation, invalid values) have unit tests in `Snip.Fd.Filters.UnitTests`.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.Filters.UnitLibrary.

## Notes

- Filed by BL-007, which ported the other filters and left `-o` out of its scope.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 7a00c353 3bd4e1bd.
