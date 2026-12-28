---
id: BL-1005
title: Make the eza created-time differential rows pass in the Linux integration job
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza, Conformance/Eza, Get-UpstreamBinaries.ps1, Set-DifferentialEnvironment.ps1, Set-DifferentialEnvironment.sh, .github/integration/Install-PinnedUpstreams.ps1, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-28
completed: 2026-12-28
---
# BL-1005 — Make the eza created-time differential rows pass in the Linux integration job

## Goal

The created-time comparisons of `snip list` with `eza` pass on the Linux integration runner.

## Context

Job 161635896072 of run 52267467910 (commit bad0bf6b) is green but 3 rows of `CreatedTimeOnUnix_IsTheBirthTime_MatchesEza` (BL-996) fail. Read its log. The rows passed in a container, so compare the runner with it.

## Acceptance criteria

- [x] All rows of `CreatedTimeOnUnix_IsTheBirthTime_MatchesEza` pass in the Linux Integration job, with nothing they check weakened.

## Notes

- Cause, measured with eza 0.23.5 in a Linux container: the runner installs the pinned x86_64 release, built with musl,
  which shows `-` for the created time. BL-996 measured the gnu build, which shows it. The file system records it in both.
- `snip list` is unchanged. The three rows now run the same release's gnu build on Linux x86_64 (ADR-0572).
- Outside `touches`, and named by no other task in Doing: `Get-UpstreamBinaries.ps1`, `Set-DifferentialEnvironment.ps1` and
  `.sh`, `.github/integration/Install-PinnedUpstreams.ps1` (one more downloaded asset, its SHA-256 recorded),
  `Documentation/` (ADR-0572, ADR-0015, ADR-0552) and `KnownDifferences.txt`.
- On the runner (run 52279868096, job 161677224093, commit 362a39d8): the three rows pass; eza 246 passed, 0 failed, 52 skipped.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 25525435.
- 2026-12-28: Doing -> Done. The three rows pass in the Linux Integration job (run 52279868096).
