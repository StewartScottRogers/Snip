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
completed: 2026-12-18
---
# BL-270 — Gate the nuget.org release on the debugging and Native AOT checks

## Goal

The release workflow does not push to nuget.org unless the managed debugging test, the Native AOT consumer test and the symbol checks passed for that exact build.

## Context

Delivers requirement item 8 (full text in BL-264's Context). Edit `.github/workflows/release.yml` after BL-266 (which owns symbol shipping and the package-folder check). The two tests are BL-267/BL-268 (`Hosts/Api/Snip.Api.AotConsumer.IntegrationTests`) and BL-269 (`Hosts/Api/Snip.Api.Debugging.IntegrationTests`). The gate's checks, from the requirement: managed debugging works, Source Link works, AOT compatibility verified, AOT consumer publish succeeds, AOT warnings resolved, release symbols preserved, disassembly available.

Add a job (or steps) that runs `dotnet test --filter "TestCategory=Integration"` for those two projects on the host RID of each OS in the existing build matrix (Windows, Linux, macOS at least), and make the push job `needs:` it.

## Acceptance criteria

- [x] `release.yml` has a gate job running both integration test projects on ubuntu, windows and macos, and the nuget.org push job lists it in `needs:`; no push step can run when the gate failed (no `if: always()` or `continue-on-error` on the gate or push).
- [x] The gate job also runs `Test-PackageSymbols.ps1` on the packed packages.
- [x] A comment in the workflow maps each of the seven requirement-8 checks to the test or script that enforces it, and each named test exists in the repository (`Grep` for the test method names).
- [x] `Documentation/Wiki/Debugging-and-Native-AOT.md` gains a "Release gate" section listing the same mapping.
- [x] `dotnet build` is clean; the workflow is read-through checked for YAML validity (state how in the Log).

## Notes

Direct pipeline. Do not alter CI's `ci.yml` (an audit guard file); if ci.yml should also run these tests on pull requests, note it as follow-up for Stewart in the Log rather than editing it.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 3b7576bd 62c60bfb d8b13cc4 b6de96ac cb54c03a.
- 2026-12-18: Implemented in release.yml. New `gate` job: matrix windows-latest, ubuntu-22.04 (the release's Linux), macos-latest, fail-fast false, `needs: [pack-tool, pack-libraries]`; each leg puts vswhere on PATH (Windows) or installs clang and zlib1g-dev (Linux), downloads this run's `snip-tool-*` and `snip-library-packages` artifacts, runs `Test-PackageSymbols.ps1 packages`, then `dotnet test -c Release --filter "TestCategory=Integration" --logger trx` for Snip.Api.AotConsumer.IntegrationTests and Snip.Api.Debugging.IntegrationTests, then the new `.github/release/Test-GateResults.ps1`. The nuget.org steps moved out of `release` into a new `nuget` job, `needs: [release, gate]`, `if: startsWith(github.ref, 'refs/tags/v')`, with no status function, so it runs only when every gate leg succeeded; it alone has `id-token: write` now. `release` (the GitHub release) `needs: [describe, gate]` with `if: !cancelled() && describe succeeded && (master || (tag && gate succeeded))`, so a numbered release also waits for the gate while master's preview never does. No `always()` or `continue-on-error` on gate or nuget. The workflow comment above `gate` maps the seven requirement-8 checks to twelve named tests and the scripts.
- 2026-12-18: Decisions. Inconclusive is a failure: measured with a scratch MSTest 4.5.2 project on SDK 10.0.405 that `Assert.Inconclusive` is reported Skipped, written to the .trx as outcome NotExecuted, and `dotnet test` exits 0; Test-GateResults.ps1 fails unless every .trx result is Passed and each of the twelve gate tests has a result (so a renamed or filtered-out test also fails the gate). The gate runs on `v*` tags and on workflow_dispatch (rehearsal), not on master's preview or pull requests: integration.yml already runs these tests there on all three OSes, the preview never reaches nuget.org, and it keeps the macOS runner count down (one extra macOS job per tag or dispatch). The script is a new file beyond `touches`; nothing else names it.
- 2026-12-18: Verified on win-x64. Both projects' Integration filter with the gate's command lines: AotConsumer 41 of 41 passed, Debugging 5 of 5 passed; Test-GateResults.ps1 on those .trx files: `ok 46 tests passed in 2 .trx files, including all 12 gate tests`, and on the scratch Inconclusive run: FAIL, exit 1. `Test-GateResults.ps1 -SelfTest` 11 of 11 under Windows PowerShell and pwsh. Every one of the twelve test method names found by grep in Hosts/Api. YAML: no actionlint here; release.yml parsed with YamlDotNet 18.1.0 from the local NuGet cache (YamlStream, which throws on syntax errors and duplicate keys): no errors, no tabs, every step has exactly one of run or uses, jobs and needs as above. `dotnet build -warnaserror` 0 warnings, 0 errors; fast tests 65 assemblies passed, none failed.
- 2026-12-18: Verified only by reading: the gate on real Linux and macOS runners (BL-268's ELF and Mach-O real-binary checks have never run there, so the first tag or dispatch may expose them), download-artifact's pattern and merge, and GitHub's handling of the `release` condition with a skipped gate. Follow-up for Stewart: ci.yml does not run these tests on pull requests (integration.yml does, without failing the run); not edited.
- 2026-12-18: Doing -> Done. release.yml gates the numbered release and the nuget.org push on a three-OS gate job running both Integration test projects and Test-PackageSymbols.ps1; an Inconclusive gate fails
