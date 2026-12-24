---
id: BL-591
title: Escape control characters in the names snip list prints as eza does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Names, Original/Eza/Snip.Eza.Render.UnitTests/Names]
requirement: none
created: 2026-12-22
completed:
---
# BL-591 — Escape control characters in the names snip list prints as eza does

## Goal

A control character in a name prints as eza 0.23.5 prints it.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found in BL-289 on Linux: a name holding U+0001 prints as `\u{1}` in eza, painted red (`ESC[31m\u{1}`, then the name's reset) when colours are on; snip prints the character itself. Which characters are escaped, how a tab or line feed prints, how it combines with quoting, and the width the grid counts are not yet measured. Snip.Eza.Metadata's RustDebugText escapes in the same form.

## Acceptance criteria

- [ ] The escaped characters, their paint and their width in the grid are pinned by unit tests to eza's measured bytes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 3228c5f5 31b25e62.
