---
id: BL-270
title: Gate the nuget.org release on the debugging and Native AOT checks
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-266, BL-267, BL-268, BL-269]
touches: [.github/workflows/release.yml, Documentation/Wiki/Debugging-and-Native-AOT.md]
requirement: none
created: 2026-12-17
completed:
---
# BL-270 — Gate the nuget.org release on the debugging and Native AOT checks

## Goal

The release workflow does not push to nuget.org unless the managed debugging test, the Native AOT consumer test and the symbol checks passed for that exact build.

## Context

Delivers requirement item 8 (full text in BL-264's Context). Edit `.github/workflows/release.yml` after BL-266 (which owns symbol shipping and the package-folder check). The two tests are BL-267/BL-268 (`Hosts/Api/Snip.Api.AotConsumer.IntegrationTests`) and BL-269 (`Hosts/Api/Snip.Api.Debugging.IntegrationTests`). The gate's checks, from the requirement: managed debugging works, Source Link works, AOT compatibility verified, AOT consumer publish succeeds, AOT warnings resolved, release symbols preserved, disassembly available.

Add a job (or steps) that runs `dotnet test --filter "TestCategory=Integration"` for those two projects on the host RID of each OS in the existing build matrix (Windows, Linux, macOS at least), and make the push job `needs:` it.

## Acceptance criteria

- [ ] `release.yml` has a gate job running both integration test projects on ubuntu, windows and macos, and the nuget.org push job lists it in `needs:`; no push step can run when the gate failed (no `if: always()` or `continue-on-error` on the gate or push).
- [ ] The gate job also runs `Test-PackageSymbols.ps1` on the packed packages.
- [ ] A comment in the workflow maps each of the seven requirement-8 checks to the test or script that enforces it, and each named test exists in the repository (`Grep` for the test method names).
- [ ] `Documentation/Wiki/Debugging-and-Native-AOT.md` gains a "Release gate" section listing the same mapping.
- [ ] `dotnet build` is clean; the workflow is read-through checked for YAML validity (state how in the Log).

## Notes

Direct pipeline. Do not alter CI's `ci.yml` (an audit guard file); if ci.yml should also run these tests on pull requests, note it as follow-up for Stewart in the Log rather than editing it.

## Log

- 2026-12-17: Created.
