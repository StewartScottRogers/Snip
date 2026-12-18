---
id: BL-223
title: Paint eza's long view header in the theme's hd style (EZA_COLORS hd=...) instead of a fixed underline
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-124]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Long/LongTable.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Long/LongListing.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/EntryListRenderer.cs, Original/Eza/Snip.Eza.Render.UnitTests/Long/HeaderStyle]
requirement: none
created: 2026-12-17
completed:
---
# BL-223 — Paint eza's long view header in the theme's hd style (EZA_COLORS hd=...) instead of a fixed underline

## Goal

`snip list -lh --color=always` paints the header cells in the theme's `hd` style, so `EZA_COLORS=hd=38;5;18` gives eza 0.23.5's bytes.

## Context

Found by BL-124 (ADR-0082). eza is EUPL-1.2: measure the pinned binary only, never read its source. Measured on Windows with eza 0.23.5: `EZA_COLORS="hd=38;5;18" eza -ldh --color=always a.txt` prints `ESC[38;5;18mModeESC[0m  ESC[38;5;18mSizeESC[0m ESC[38;5;18mDate ModifiedESC[0m ESC[38;5;18mNameESC[0m`; the default `hd` is `4` (underline). `LongTable` (BL-123) writes a fixed `ESC[4m` when `LongListing.UnderlineHeader` is set; give `LongListing` an optional header style (an `init` property, so existing constructors and tests stay as they are) and have `EntryListRenderer` pass `ColourScheme.Theme["hd"]`. Take settings as plain parameters.

## Acceptance criteria

- [ ] A header with a custom `hd` style (and the default one, and no colour) prints as measured on eza 0.23.5, pinned by unit tests in Snip.Eza.Render.UnitTests/Long/HeaderStyle.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 110f6339 4ecbba08.
