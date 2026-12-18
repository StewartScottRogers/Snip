---
id: BL-266
title: Ship native debug symbols and symbol packages from the release workflow
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-264, BL-265]
touches: [.github/workflows/release.yml]
requirement: none
created: 2026-12-17
completed:
---
# BL-266 — Ship native debug symbols and symbol packages from the release workflow

## Goal

The release workflow publishes every package with its .snupkg and ships a native debug-symbol artifact for each of the 12 native AOT binaries (snip and snip-mcp, six RIDs) without stripping them away.

## Context

Delivers requirement items 4 and 5 (full text in BL-264's Context) as decided by BL-264's ADR; build config comes from BL-265. Edit `.github/workflows/release.yml` (not an audit path). Today it builds 6 native-AOT `snip` binaries with `dotnet publish -r <rid>`, packs 15 packages and the push step globs `*".$version.nupkg"` and requires exactly 15. Also look at how it creates release assets, `SHA256SUMS` and `resources.json` (find them with grep) and extend those, not replace.

Per the ADR: Windows keeps the `.pdb`, Linux gets a separate `.dbg` (objcopy --only-keep-debug, then `--add-gnu-debuglink`, keeping the binary's build-id) only if the publish output does not already provide one, macOS gets a `.dSYM` (dsymutil). `StripSymbols` must not be set to remove symbols without the separate artifact. Package native symbols as the ADR decides.

## Acceptance criteria

- [ ] After the pack step, the workflow runs `Test-PackageSymbols.ps1` (from BL-265) on the package folder and fails the job when it exits non-zero.
- [ ] The nupkg count check still requires exactly 15 `.nupkg` (it must not count `.snupkg` files) and a new check requires one `.snupkg` per managed package named by the ADR; a unit-style script test or a dry run documented in Notes shows both checks on a sample folder.
- [ ] The push step pushes the `.snupkg` files to nuget.org (the NuGet symbol server accepts them with the same key) after their `.nupkg`.
- [ ] For each of the 12 native binaries the job uploads the platform symbol file (`.pdb`, `.dbg` or `.dSYM` zipped) as a release asset next to it, and `SHA256SUMS` and `resources.json` list them.
- [ ] No step strips a published binary unless the matching symbol file was produced first (the YAML shows the order).
- [ ] The workflow YAML is valid: `actionlint .github/workflows/release.yml` exits 0 if actionlint is installed, otherwise the Log states the read-through (no tabs, consistent indentation, every new step has a `name` and a `run` or `uses`); `dotnet build` is clean.

## Notes

Cannot run the real workflow locally; the acceptance checks are on the file's content and on helper scripts it calls (put new logic in a script under the repository root or `DarkFactory/`-style location and call it, so it can be tested). If the helper script is new, give it a Pester-free `-SelfTest` switch like the other scripts here.

## Log

- 2026-12-17: Created.
