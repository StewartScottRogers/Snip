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
completed: 2026-12-18
---
# BL-223 — Paint eza's long view header in the theme's hd style (EZA_COLORS hd=...) instead of a fixed underline

## Goal

`snip list -lh --color=always` paints the header cells in the theme's `hd` style, so `EZA_COLORS=hd=38;5;18` gives eza 0.23.5's bytes.

## Context

Found by BL-124 (ADR-0082). eza is EUPL-1.2: measure the pinned binary only, never read its source. Measured on Windows with eza 0.23.5: `EZA_COLORS="hd=38;5;18" eza -ldh --color=always a.txt` prints `ESC[38;5;18mModeESC[0m  ESC[38;5;18mSizeESC[0m ESC[38;5;18mDate ModifiedESC[0m ESC[38;5;18mNameESC[0m`; the default `hd` is `4` (underline). `LongTable` (BL-123) writes a fixed `ESC[4m` when `LongListing.UnderlineHeader` is set; give `LongListing` an optional header style (an `init` property, so existing constructors and tests stay as they are) and have `EntryListRenderer` pass `ColourScheme.Theme["hd"]`. Take settings as plain parameters.

## Acceptance criteria

- [x] A header with a custom `hd` style (and the default one, and no colour) prints as measured on eza 0.23.5, pinned by unit tests in Snip.Eza.Render.UnitTests/Long/HeaderStyle.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- 2026-12-18: Measured eza 0.23.5 `-ldh --color=always` on Windows x64 and Linux x86_64 (WSL), which agree: `hd=38;5;18` paints each header `ESC[38;5;18m...ESC[0m`; default and `hd=` underline (`ESC[4m`); `hd=0` leaves the headers bare; `LS_COLORS=hd=32` is ignored (not an LS_COLORS key); `reset` keeps `hd` (`reset:hd=32` and `hd=32:reset` both paint `ESC[32m`); `--color=never` is bare. `LongListing.HeaderStyle` (init, null = underline) is painted with `AnsiStyle.Paint`; `EntryListRenderer` passes `Colours.Theme["hd"]`. eza's theme.yml file is not read by Snip at all yet, so it was not measured here.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 110f6339 4ecbba08.
- 2026-12-18: Doing -> Done. snip list -lh --color=always paints headers in EZA_COLORS hd (default underline, hd=0 bare), matching eza 0.23.5
