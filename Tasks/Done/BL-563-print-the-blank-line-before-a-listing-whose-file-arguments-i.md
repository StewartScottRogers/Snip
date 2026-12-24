---
id: BL-563
title: Print the blank line before a listing whose file arguments -I hides as eza does
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing, Original/Eza/Snip.Eza.UnitTests]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-563 — Print the blank line before a listing whose file arguments -I hides as eza does

## Goal

snip list prints the empty line eza 0.23.5 prints before a directory's heading when -I hides every file argument given beside it.

## Context

Found in BL-287. With the pinned eza 0.23.5, `eza -1 -I "*.py" a.py sub/b.py target` prints an empty line, then `target:` and its entries; snip starts at `target:`. It is the same with -l. The separating line seems to depend on file arguments being given, not on any being shown. EzaListingWriter writes the sections. eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read its source.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only an empty line differs, when -I hides every FILE given. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests in Snip.Eza.UnitTests pin eza's measured output for hidden file arguments beside one directory and beside two, in lines, long and tree views.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.UnitLibrary passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only an empty line differs, when -I hides every FILE given.
