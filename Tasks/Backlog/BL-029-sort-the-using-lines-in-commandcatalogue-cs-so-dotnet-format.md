---
id: BL-029
title: Sort the using lines in CommandCatalogue.cs so dotnet format passes
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs]
requirement: none
created: 2026-12-16
completed:
---
# BL-029 — Sort the using lines in CommandCatalogue.cs so dotnet format passes

## Goal

`dotnet format --verify-no-changes` is clean for the whole solution.

## Context

Found in BL-005: it reports "error IMPORTS: Fix imports ordering" at `CommandCatalogue.cs(1,1)`, where `Snip.Command.Abstractions` is listed before `Snip.Bat`. The order dates from the scaffold commit.

## Acceptance criteria

- [ ] `dotnet format --verify-no-changes` exits 0.
- [ ] `dotnet build` is clean and the fast tests pass.

## Notes

## Log

- 2026-12-16: Created.
