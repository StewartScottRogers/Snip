---
id: BL-591
title: Escape control characters in the names snip list prints as eza does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/EntryListRenderer.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0334-snip-list-escapes-the-control-characters-of-a-name-that-eza-escapes-and-no-others.md, Documentation/Planning/Decisions/README.md, Original/Eza/Snip.Eza.Render.UnitLibrary/Names, Original/Eza/Snip.Eza.Render.UnitTests/Names]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-591 — Escape control characters in the names snip list prints as eza does

## Goal

A control character in a name prints as eza 0.23.5 prints it.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found in BL-289 on Linux: a name holding U+0001 prints as `\u{1}` in eza, painted red (`ESC[31m\u{1}`, then the name's reset) when colours are on; snip prints the character itself. Which characters are escaped, how a tab or line feed prints, how it combines with quoting, and the width the grid counts are not yet measured. Snip.Eza.Metadata's RustDebugText escapes in the same form.

## Acceptance criteria

- [x] The escaped characters, their paint and their width in the grid are pinned by unit tests to eza's measured bytes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

- Measured on eza 0.23.5, Linux x86_64, in containers; ADR-0334 records it. U+0001 to U+001F and U+007F are escaped and painted `cc`;
  C1 controls (U+0080 to U+009F) are not, and snip matches that.
- `touches` widened: `EntryListRenderer.cs` passes the theme's `cc` style to the name cell (one line); the ADR, its index row and the
  project's CLAUDE.md record the decision. No task in Doing named them.
- `snip list` on Linux printed eza's bytes for every measured case but one, the paint of an escape in a FILE's parent: BL-795.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 3228c5f5 31b25e62.
- 2026-12-23: Doing -> Done. snip list writes C0 control characters and DEL in names, link targets, parents and headings as eza 0.23.5's escapes, painted cc and counted in the grid.
