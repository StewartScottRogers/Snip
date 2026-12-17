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
completed:
---
# BL-031 — Sort the using directives in CommandCatalogue.cs

## Goal

`dotnet format --verify-no-changes` passes on the whole solution.

## Context

Found by BL-028: the format check fails with "error IMPORTS: Fix imports ordering" on line 1 of `CommandCatalogue.cs`, where `using Snip.Command.Abstractions;` stands before `using Snip.Bat;`. Run `dotnet format` and keep only the change to that file.

## Acceptance criteria

- [ ] `dotnet format --verify-no-changes` exits 0.
- [ ] `dotnet build` is clean and the fast tests pass.

## Notes

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 29b2499a 3d836d5e.
