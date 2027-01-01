---
id: BL-597
title: Read the macOS appearance setting for snip view --theme=auto:system
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Themes.UnitLibrary/Selection/ThemeSelector.cs, Original/Bat/Snip.Bat.Themes.UnitTests/Selection/ThemeSelectorTests.cs, Original/Bat/Snip.Bat.UnitLibrary/ColourSchemes, Original/Bat/Snip.Bat.UnitTests/ColourSchemes, Original/Bat/Snip.Bat.UnitLibrary/BatSystem.cs, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-597 — Read the macOS appearance setting for snip view --theme=auto:system

## Goal

On macOS, snip view --theme=auto:system picks the dark or light theme from the system appearance, as bat 0.27.0 does.

## Context

ThemeSelector writes "only supported on macOS" on every platform. On macOS bat (src/theme.rs, color_scheme_from_system) reads AppleInterfaceStyle from ~/Library/Preferences/.GlobalPreferences.plist: Dark is dark, anything else or no key is light, an unreadable file is no colour scheme. The file is usually a binary plist, which the BCL does not read. Put the read behind a seam; found in BL-295 (ADR-0217).

## Acceptance criteria

- [x] Unit tests over a fake preferences file pin: Dark gives --theme-dark, another value or no key gives --theme-light, an unreadable file gives the default dark theme, and off macOS the warning is unchanged.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary,Snip.Bat.Themes.UnitLibrary passes every gate.

## Notes

- Widened touches to BatSystem.cs (one doc line: the platform now also gates the appearance read), the project CLAUDE.md, ADR-0539 and KnownDifferences.txt; no task in Doing named them.
- Built from bat v0.27.0 src/theme.rs; not measured on macOS. Binary and XML property lists are read; the ASCII form is a KnownDifferences line.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: ba61ba4c 207c4e61.
- 2026-12-27: Doing -> Done. snip view --theme=auto:system follows the macOS appearance as bat does
