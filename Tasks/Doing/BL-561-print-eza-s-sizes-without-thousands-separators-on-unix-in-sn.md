---
id: BL-561
title: Print eza's sizes without thousands separators on Unix in snip list
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Metadata.UnitLibrary/EntrySizeFormatter.cs, Original/Eza/Snip.Eza.Metadata.UnitTests, Original/Eza/Snip.Eza.Render.UnitLibrary/Rendering/LongCells.cs, Original/Eza/Snip.Eza.Render.UnitTests/Rendering/LongCellsTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-561 — Print eza's sizes without thousands separators on Unix in snip list

## Goal

snip list prints a size of 1,000 bytes or more under -B (and any other grouped size) without commas on Linux and macOS, as eza 0.23.5's Linux build does.

## Context

Measured in BL-287 with the pinned eza 0.23.5 Linux x86_64 musl release in a container: `eza -lB` on a 5063-byte file prints `5063`, with LC_ALL C, en_US.UTF-8 and de_DE.UTF-8 alike, where the Windows build prints `5,063`. EntrySizeFormatter.FormatBytes always writes commas (ADR-0045 records them "as measured", on Windows). Snip.Eza.Code already chooses by EzaHost.Windows (CodeNumbers, ADR-0201); RenderSettings.Windows carries the same answer to LongCells. eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read its source.

## Acceptance criteria

- [ ] Unit tests pin `5063` for the Unix answer and `5,063` for the Windows answer of the -B size and blocksize cells, and the Windows output is unchanged.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Metadata.UnitLibrary,Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: a64fc0b2 5c7cd632.
