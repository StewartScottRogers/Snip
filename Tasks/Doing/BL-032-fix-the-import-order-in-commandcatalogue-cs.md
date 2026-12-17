---
id: BL-032
title: Fix the import order in CommandCatalogue.cs
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs]
requirement: none
created: 2026-12-16
completed:
---
# BL-032 — Fix the import order in CommandCatalogue.cs

## Goal

`dotnet format --verify-no-changes` reports nothing in CommandCatalogue.cs.

## Context

It reports `CommandCatalogue.cs(1,1): error IMPORTS: Fix imports ordering`. The file has been so since the solution was scaffolded; found while verifying BL-011. Run `dotnet format` on that one file.

## Acceptance criteria

- [ ] `dotnet format --verify-no-changes --include CommandLine/Composition/` exits 0.
- [ ] `dotnet build` is clean and the fast tests pass.

## Notes

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 43f426e7 3d836d5e.
