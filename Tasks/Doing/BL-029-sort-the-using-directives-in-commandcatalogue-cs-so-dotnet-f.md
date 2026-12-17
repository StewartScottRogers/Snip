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
completed:
---
# BL-029 — Sort the using directives in CommandCatalogue.cs so dotnet format passes

## Goal

`dotnet format --verify-no-changes` passes on the whole solution.

## Context

`using Snip.Command.Abstractions;` comes before `using Snip.Bat;` in `CommandCatalogue.cs`, so the format check reports "Fix imports ordering". Found during BL-014; it was there before that task.

## Acceptance criteria

- [ ] `dotnet format --verify-no-changes` exits 0.

## Notes

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 29b2499a.
