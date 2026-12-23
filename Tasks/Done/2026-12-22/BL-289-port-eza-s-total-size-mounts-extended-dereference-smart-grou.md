---
id: BL-289
title: Port eza's --total-size, --mounts, --extended, --dereference, --smart-group and --short-nix into snip list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-097]
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing, Original/Eza/Snip.Eza.UnitLibrary/Settings, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Metadata.UnitLibrary, Original/Eza/Snip.Eza.Metadata.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/EzaHost.cs, Original/Eza/Snip.Eza.UnitLibrary/EzaCommand.cs, Original/Eza/Snip.Eza.UnitLibrary/EzaAiHelp.cs, Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.Render.UnitLibrary, Original/Eza/Snip.Eza.Render.UnitTests, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0216-snip-list-reads-link-targets-attributes-and-mounts-through-their-own-seams.md, Conformance/Eza]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-289 — Port eza's --total-size, --mounts, --extended, --dereference, --smart-group and --short-nix into snip list

## Goal

snip list --total-size, -M/--mounts, -@/--extended, -X/--dereference, --smart-group and --short-nix behave as eza 0.23.5 does on Windows and Linux.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read eza's or exa's source; measure the pinned eza 0.23.5 binary (Get-UpstreamBinaries.ps1) and read its documentation only. BL-097 wired snip list (Original/Eza/Snip.Eza.UnitLibrary: EzaCommand, Settings/, Listing/); until this task lands the options below answer through Settings/EzaUnportedOptions.cs (exit 2, 'snip list: --X is not yet ported from eza.'). Measured in BL-097 on Windows: --total-size changes nothing there (directories still show '-'); the others need measuring on Windows and on Linux (the Linux x86_64 release under WSL), each platform's answer pinned in its own test.

## Acceptance criteria

- [x] Each of the six options is removed from EzaUnportedOptions and pinned by a unit test of its measured effect (per platform where it differs).
- [x] snip --ai-help lists them among the options that work.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.UnitLibrary,Snip.Eza.Metadata.UnitLibrary passes every gate.

## Notes

Touches widened: the options change name painting, long-view cells and lines below a row (Snip.Eza.Render), need new readers
in EzaHost, leave EzaCommand without its unported branch, and record a decision (ADR-0216). No other task in Doing named them.
Conformance/Eza was added once BL-301 had landed: the differential tests now cover the six options.

Measured on the pinned eza 0.23.5: Linux x86_64 in a container, and Windows x64. macOS has no eza binary, so it follows Linux.

Checked on 2026-12-22: 100% line and branch coverage and no failing member in the three eza libraries; the differential tests pass
on Windows (86, 4 for other platforms skipped). On Linux as root 85 pass and 3 older cases fail, on the owner colours alone (BL-590).

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 40717b0f f7ed290f d68da128.
- 2026-12-22: Doing -> Done. All six options work as eza 0.23.5 on Windows and Linux; follow-ups filed.
