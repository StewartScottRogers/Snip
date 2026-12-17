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
completed: 2026-12-16
---
# BL-032 — Fix the import order in CommandCatalogue.cs

## Goal

`dotnet format --verify-no-changes` reports nothing in CommandCatalogue.cs.

## Context

It reports `CommandCatalogue.cs(1,1): error IMPORTS: Fix imports ordering`. The file has been so since the solution was scaffolded; found while verifying BL-011. Run `dotnet format` on that one file.

## Acceptance criteria

- [x] `dotnet format --verify-no-changes --include CommandLine/Composition/` exits 0.
- [x] `dotnet build` is clean and the fast tests pass.

## Notes

- Only change: `using Snip.Bat;` now comes before `using Snip.Command.Abstractions;`, as `dotnet format` writes it. No test added: import order has no behaviour.
- Checked: format exits 0 for `CommandLine/Composition/` and for the whole solution; build has 0 warnings; the fast tests pass; Snip.Composition.UnitLibrary measures 100% line and branch.
- BL-029 and BL-031 ask for the same one-line change and were in Doing on other lanes at the same time. Whichever lands second has nothing left to change. The file is `merge=union`, so check after integrating that no `using` line is doubled.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 43f426e7 3d836d5e.
- 2026-12-16: Doing -> Done. dotnet format --verify-no-changes passes: the imports in CommandCatalogue.cs are in order
