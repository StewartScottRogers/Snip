---
id: BL-804
title: Download the other pinned upstream tools on the Linux Integration runner
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml, Documentation/Planning/Decisions/ADR-0015-download-pinned-upstream-binaries.md]
requirement: none
created: 2026-12-23
completed:
---
# BL-804 — Download the other pinned upstream tools on the Linux Integration runner

## Goal

The Linux job of the Integration tests workflow compares fd, ripgrep, gdu, eza, bat, jq and Miller with their pinned releases, as it already does for fzf.

## Context

Approved by Stewart on 2026-12-23, knowing that it makes those runs longer. Today `.github/workflows/integration.yml` downloads only the pinned fzf, and only on Linux, so every other differential test ends Inconclusive there. Measured on run 51491197372 (cd1dc0a6, ubuntu-latest): Miller 9 passed and 1,862 skipped, Ripgrep 2 passed and 301 skipped. A difference that shows only on Linux is found by nobody unless a lane runs a container.

Start at the step "Install the pinned fzf". `Get-UpstreamBinaries.ps1` trusts an asset's SHA-256 on first use (ADR-0015) and a fresh runner always is one, so each tool needs its expected hash recorded first, as fzf's is. Take each hash from the release's own checksums where it publishes them, and otherwise say in the workflow where it came from. `Set-DifferentialEnvironment.ps1` names the `SNIP_UPSTREAM_*` variables and checks each version. A tool that cannot be fetched must leave its own tests Inconclusive and not stop the others.

duff and csvkit have no release binary and stay as they are. Windows and macOS are not part of this task. The upstream programs run in this job, so give the download and test steps no secret or token they do not need.

Known failures on Linux at filing: five `--archive-browsing` export rows of gdu (BL-166). Integration failures do not fail the run (`INTEGRATION_FAILURES_FAIL_THE_RUN`), and this task does not change that.

## Acceptance criteria

- [ ] In a run on GitHub of the changed workflow, the Linux job's log shows each of the seven tools at its pinned version and its differential tests compared, not skipped, with the counts before and after under Notes.
- [ ] A wrong hash for one tool fails only that tool's download, shown by a run or by the same commands run locally.
- [ ] Every test that fails in that run is fixed or has a task of its own, named under Notes.
- [ ] The workflow's opening comment and ADR-0015 say which tools are compared where, and the job's time before and after is under Notes.

## Notes
## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 4bf8ca22 0acd094a ff2553df fd6aade7.
