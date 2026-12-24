---
id: BL-031
title: Sort the using directives in CommandCatalogue.cs
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs]
requirement: none
created: 2026-12-16
completed: 2026-12-24
---
# BL-031 — Sort the using directives in CommandCatalogue.cs

## Goal

`dotnet format --verify-no-changes` passes on the whole solution.

## Context

Found by BL-028: the format check fails with "error IMPORTS: Fix imports ordering" on line 1 of `CommandCatalogue.cs`, where `using Snip.Command.Abstractions;` stands before `using Snip.Bat;`. Run `dotnet format` and keep only the change to that file.

## Acceptance criteria

- [x] The work was done elsewhere: BL-029, all in `Done`.

## Notes

- Duplicate of BL-029: same goal, same `touches`, same one-line change. Lane 5 claimed BL-029 before this task was claimed, so no code was changed here and neither criterion was checked. `CommandCatalogue.cs` is `merge=union`, so two lanes reordering its lines risks repeated `using` lines.
- Look again only if BL-029 ends without the directives sorted.

Closed by BL-928 as already done elsewhere: BL-029.

The criteria before that, none of them ticked:

- `dotnet format --verify-no-changes` exits 0.
- `dotnet build` is clean and the fast tests pass.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 29b2499a 3d836d5e.
- 2026-12-16: Doing -> Deferred. Duplicate of BL-029, which lane 5 is already doing; look again only if BL-029 ends without sorting the directives
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 8305cb4a.
- 2026-12-24: Doing -> Done. No open work: done by BL-029 (ADR-0395, BL-928).
