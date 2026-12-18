---
id: BL-343
title: Wire LinkNameCell into snip list's one-line and long views (link -> target)
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-165]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/EntryListRenderer.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Rendering/ListedEntry.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaRowRenderer.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaLinkResolution.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListedEntries.cs, Original/Eza/Snip.Eza.Render.UnitTests/EntryListRendererTests.cs, Original/Eza/Snip.Eza.UnitTests/Listing]
requirement: none
created: 2026-12-18
completed:
---
# BL-343 — Wire LinkNameCell into snip list's one-line and long views (link -> target)

## Goal

`snip list -1` and `snip list -l` print a symbolic link as `link -> target` exactly as eza 0.23.5 does, through `Snip.Eza.Render.Names.Links.LinkNameCell`.

## Context

BL-165 (ADR-0157) built `LinkNameCell`, `LinkTarget`, `LinkStyles` and `LinkTargetPath` in `Original/Eza/Snip.Eza.Render.UnitLibrary/Names/Links/` from measurements of the pinned binary on Linux (WSL) and Windows, but nothing calls them yet: the one-line and long views still print a link's name alone. The caller must read the link's stored target (readlink), resolve it through any chain to its final kind (a missing target or a loop is broken), pass `LinkStyles.FromTheme`/`LinkStyles.Plain`, the target's `EzaTheme.FileNameStyle` (or `mp` for a mount point) and `LinkPathFlavour.Windows` or `Unix` by platform. The grid and grid-details views show no target (they mark the link `@` under -F); there eza paints a broken link's own name in `or`, not `ln`. eza is EUPL-1.2: measure the binary, never read its source.

## Acceptance criteria

- [ ] `snip list -1 --color=always` and `snip list -l` on a fixture with a link to a file, to a directory, to a path in a subdirectory and a broken link print what eza 0.23.5 prints, pinned by unit tests in Snip.Eza.UnitTests and Snip.Eza.Render.UnitTests (Linux answers in tests excluded from Windows where symbolic links are needed).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary,Snip.Eza.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
