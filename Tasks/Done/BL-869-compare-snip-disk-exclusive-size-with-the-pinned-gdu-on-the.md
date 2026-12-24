---
id: BL-869
title: Compare snip disk --exclusive-size with the pinned gdu on the macOS Integration runner
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-677]
touches: [Get-UpstreamBinaries.ps1, .github/workflows/integration.yml, .github/integration/Install-PinnedUpstreams.ps1, .github/integration/Write-IntegrationTestSummary.ps1, Documentation/Planning/Decisions/ADR-0015-download-pinned-upstream-binaries.md, Documentation/Planning/Decisions/ADR-0264-snip-disk-measures-exclusive-size-after-the-walk-and-opens-no-link-pipe-or-device.md, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduDatabaseDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduSizeMeasureDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduIgnoreFileDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduNameDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduTerminalDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-869 — Compare snip disk --exclusive-size with the pinned gdu on the macOS Integration runner

## Goal

The macOS job of the Integration tests workflow compares `snip disk --exclusive-size` with the pinned gdu 6.0.0 on APFS clones.

## Context

Filed by BL-677. **Question for Stewart:** may the macOS Integration job download the pinned gdu? BL-804 was approved for Linux only, and BL-814 asks the same for jq. If yes, assign this to Claude. It also starts the other gdu comparisons on macOS, which have never run there, so expect differences to file.

The SHA-256 of `gdu_darwin_arm64.tgz`, as GitHub gives it for the release asset, is 7c149764a74b7d153a0d192109fa6d35162ccaaa517e5661816949ff1c1b1933. Record it first, as the workflow does for the Linux assets (ADR-0015).

## Acceptance criteria

- [x] In a run on GitHub, the macOS job's log shows gdu 6.0.0 installed and `ExclusiveSize_SharedExtents_MatchesGdu ("temporary")` compared, not skipped.
- [x] ADR-0264 says what was measured, and each other gdu difference on macOS has a task.

## Notes

- 2026-12-24: Stewart approved it: the macOS Integration job may download the pinned gdu 6.0.0. The approval is for gdu only; jq has its own (BL-814).
- **The asset.** `macos-latest` is `macos-26-arm64` (log of job 159391009594), so `gdu_darwin_arm64.tgz`. Its SHA-256, computed from the download, is the one above, GitHub's own digest and the one in the release's `sha256sums.txt`.
- **Touches widened.** The workflow step could not run on macOS as it was: it used `timeout`, which macOS has not. Its logic is now `.github/integration/Install-PinnedUpstreams.ps1`, with one line per tool and kind of runner, and `Get-UpstreamBinaries.ps1 -RequireRecordedHash` refuses an asset without a recorded hash before it downloads it. `Write-IntegrationTestSummary.ps1` prints the upstreams compared, the counts per project and each passed test, which `dotnet test` does not name.
- **Tests that left out macOS as unmeasured now run there**: disk usage, errors with the system's text, `--db` errors, ignore files, annexed and exclusive sizes, closed directories and odd names in UTF-8. Still left out, with the reason beside the condition: names that are not UTF-8, which APFS refuses, and the terminal tests, which need util-linux's `script` (BL-883). The terminal UI tests are for Windows' pseudo-terminal. `GduPipeRootDifferentialTests` was BL-861's: BL-882.
- An absolute path to ignore would have matched nothing on macOS, whose temporary directory is reached through the link `/var`: the test now gives the resolved path.
- **Measured on a Mac:** run 51605342217 at c11390b7, job 159531579717: gdu 6.0.0 installed, both `temporary` rows passed; the Gdu project had 236 passed, 6 failed, 127 skipped. Five failures are the `--archive-browsing` exports of BL-166; the sixth, a size of 1e19, is BL-906.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 038815f0 7a673397.
- 2026-12-24: Doing -> Blocked. Waits for a macOS run on GitHub that holds this change, which the coordinating session follows. In the log of the job "Integration tests (macos-latest)": (1) the step "Install the pinned upstreams" must end with "The tests on this runner (Darwin arm64) compare Snip with 1 of the 1 upstreams recorded for it: gdu v6.0.0."; (2) the step "Report Integration tests" must name SNIP_UPSTREAM_GDU, and in its group of passed tests ExclusiveSize_SharedExtents_MatchesGdu ("temporary"), or name that row as FAILED; (3) its line for snip.conformance.gdu.integrationtests has the counts. Each FAILED row of that project needs a fix or a task (the five --archive-browsing exports have BL-166), and ADR-0264 then says what was measured.
- 2026-12-24: Blocked -> Doing. A macOS run holds the change Criteria at claim: 038815f0 7a673397.
- 2026-12-24: Doing -> Done. Run 51605342217 compared both programs on APFS clones and they agree
