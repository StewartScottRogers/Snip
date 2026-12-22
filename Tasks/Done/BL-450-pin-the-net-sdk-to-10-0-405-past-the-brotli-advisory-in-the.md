---
id: BL-450
title: Pin the .NET SDK to 10.0.405, past the Brotli advisory in the 10.0.401 build packages
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [global.json]
requirement: none
created: 2026-12-21
completed: 2026-12-21
---
# BL-450 — Pin the .NET SDK to 10.0.405, past the Brotli advisory in the 10.0.401 build packages

## Goal

`global.json` pins SDK 10.0.405, so no build can use the Native AOT packages that GHSA-p3jp-9v83-76w9 (CVE-2026-111497) names.

## Context

Found by BL-384 and BL-445: a restore with SDK 10.0.401 in WSL fails with NU1903 for `Microsoft.DotNet.ILCompiler` 10.0.12. The advisory, https://github.com/advisories/GHSA-p3jp-9v83-76w9, is a high severity out-of-bounds write in .NET's Brotli decoder; in 10.0 it affects versions before 10.0.14. SDK 10.0.405 bundles 10.0.16. `global.json` pins 10.0.401 with `rollForward: latestFeature`, so a machine with only 10.0.401 is accepted; CI's Linux job already uses 10.0.405. Snip's code calls no .NET Brotli API, so shipped code is not known to be exposed. Keep `rollForward` as it is, and never turn the NuGet audit off. Correct any document that states the pinned version as current; an ADR's record of a past measurement stays.

## Acceptance criteria

- [x] `global.json` pins 10.0.405 with `rollForward` unchanged.
- [x] `dotnet restore` of the solution reports no NU1903.
- [x] `dotnet build` is clean and the fast tests are green.

## Notes

- `dotnet restore --force` with SDK 10.0.405: no NU1903. `dotnet build -warnaserror`: 0 warnings.
- No other document states 10.0.401 as current; ADR-0122 records what was measured on 2026-12-17 and stays. `ci.yml` reads `global.json`, so it needs no change.
- BL-451 filed: `Setup-UnixFactoryHost.sh` accepts any 10.0 SDK, one older than the pin included.

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: d21b8397 16eb3b09 e4d345af.
- 2026-12-21: Doing -> Done. global.json pins SDK 10.0.405, so no build uses the ILCompiler packages GHSA-p3jp-9v83-76w9 names
