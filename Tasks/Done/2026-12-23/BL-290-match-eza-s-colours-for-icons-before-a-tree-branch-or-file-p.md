---
id: BL-290
title: Match eza's colours for icons before a tree branch or FILE parent, the running user's cells, link targets and EZA_GRID_ROWS in snip list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-097]
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Render.UnitLibrary, Original/Eza/Snip.Eza.Render.UnitTests, Original/Eza/Snip.Eza.Metadata.UnitLibrary/Reading, Original/Eza/Snip.Eza.Metadata.UnitTests/Reading, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0159-eza-symbolic-link-targets-are-split-and-painted-as-measured.md, Documentation/Planning/Decisions/ADR-0237-snip-list-shows-link-targets-the-running-user-and-grid-rows-as-measured.md, Tasks/Backlog/BL-590-paint-your-own-user-and-groups-in-snip-list-l-as-eza-does-on.md]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-290 — Match eza's colours for icons before a tree branch or FILE parent, the running user's cells, link targets and EZA_GRID_ROWS in snip list

## Goal

snip list's coloured output matches eza 0.23.5 byte for byte in the cases BL-097 left approximate.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read eza's or exa's source; measure the pinned eza 0.23.5 binary (Get-UpstreamBinaries.ps1) and read its documentation only. BL-097 wired snip list (Original/Eza/Snip.Eza.UnitLibrary: EzaCommand, Settings/, Listing/); until this task lands the options below answer through Settings/EzaUnportedOptions.cs (exit 2, 'snip list: --X is not yet ported from eza.'). BL-097 matches plain output and most colours. Left approximate: (1) with icons shown, a tree branch or a FILE's parent before an icon (EzaRowRenderer.Prefixed writes a reset instead of eza's switch to the icon style; EzaListingWriter.ArgumentRow prints the parent unpainted when icons are on, since eza prints the icon before the parent); (2) the user and group cells' uu/gu styles need the running user's and groups' IDs (RenderSettings.CurrentUserId and CurrentGroupIds are left unset); (3) a symbolic link's target in the long view, not yet measured; (4) EZA_GRID_ROWS, read into EzaEnvironment.GridRows but not given to the grid-details view.

## Acceptance criteria

- [x] Unit tests pin eza's measured bytes for --icons=always --color=always with -T and with a FILE that has a parent.
- [x] Unit tests pin the uu and gu styles for the running user's entries on Linux and macOS (marked to run off Windows only).
- [x] Unit tests pin the long view of a symbolic link and EZA_GRID_ROWS's effect, as measured.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.UnitLibrary,Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- `touches` widened (no task in Doing named these files): the running user needs a reader in Snip.Eza.Metadata and a seam in EzaHost; the grid rows and link targets are laid out in Snip.Eza.Render's EntryListRenderer, Grid and Long; ADR-0159's rule for broken links' hyperlinks was wrong.
- The rules, as measured, are in ADR-0237. The running user's cells were cut from BL-590, and BL-347's work is done here.
- `-G` without a terminal or a width still lists one entry a line; that is BL-588's.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: c0964124 eb57bdb9 d90de150 4520df17.
- 2026-12-23: Doing -> Done. Icons, the running user's cells, link targets and EZA_GRID_ROWS match eza 0.23.5 on Linux and Windows (ADR-0237).
