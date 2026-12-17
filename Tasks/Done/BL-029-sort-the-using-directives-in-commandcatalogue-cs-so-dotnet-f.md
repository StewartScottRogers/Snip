---
id: BL-029
title: Sort the using directives in CommandCatalogue.cs so dotnet format passes
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-029 — Sort the using directives in CommandCatalogue.cs so dotnet format passes

## Goal

`dotnet format --verify-no-changes` passes on the whole solution.

## Context

`using Snip.Command.Abstractions;` comes before `using Snip.Bat;` in `CommandCatalogue.cs`, so the format check reports "Fix imports ordering". Found during BL-014; it was there before that task.

## Acceptance criteria

- [x] `dotnet format --verify-no-changes` exits 0.

## Notes

- `using Snip.Command.Abstractions;` now sits between `Snip.Bat` and `Snip.Csvkit`, the order `dotnet format` wants. Only that line moved, so no test was added. Build, fast tests and the quality gates for Snip.Composition.UnitLibrary pass.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 29b2499a.
- 2026-12-16: Doing -> Done. dotnet format --verify-no-changes passes on the whole solution
