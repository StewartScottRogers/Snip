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
completed: 2026-12-23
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

- [x] In a run on GitHub of the changed workflow, the Linux job's log shows each of the seven tools at its pinned version and its differential tests compared, not skipped, with the counts before and after under Notes.
- [x] A wrong hash for one tool fails only that tool's download, shown by a run or by the same commands run locally.
- [x] Every test that fails in that run is fixed or has a task of its own, named under Notes.
- [x] The workflow's opening comment and ADR-0015 say which tools are compared where, and the job's time before and after is under Notes.

## Notes

**Before and after**, Linux job. Before is run 51491197372 (cd1dc0a6), after is run 51508724151 (branch `factory/BL-804-ci`, started by hand, macOS and Windows jobs cancelled once the Linux job had ended). Passed / failed / skipped:

| Tool, pinned | Before | After |
|---|---|---|
| fd 10.5.2 | 0 / 0 / 45 | 65 / 0 / 0 |
| ripgrep 16.0.0 | 2 / 0 / 301 | 307 / 0 / 8 |
| gdu 6.0.0 | 0 / 0 / 251 | 222 / 5 / 34 |
| eza 0.23.5 | 0 / 0 / 116 | 126 / 1 / 8 |
| bat 0.27.0 | 0 / 0 / 148 | 143 / 5 / 0 |
| jq 1.8.2 | 0 / 0 / 264 | 253 / 1 / 10 |
| Miller 6.24.0 | 9 / 0 / 1,862 | 1,900 / 3 / 9 |
| fzf 0.76.0 (already compared) | 228 / 0 / 0 | 228 / 0 / 0 |

The totals grew because tests were added between the two commits. What is still skipped is for Windows only, but for five ripgrep known differences (BL-484, BL-485, BL-755).

**Time.** The Linux job took 10 min 51 s before and 11 min 40 s after: the Integration tests step 5 min 56 s and 8 min 5 s, the download step 5 s and 12 s. The machines may differ, so read these as one sample each.

**The 15 failures**, by cause:

- gdu, 5 rows of `Export_WholeOrCut_MatchesGdu` with `--archive-browsing`: BL-166.
- bat, 5 rows of `LanguageTable_MatchesBat`: BL-805.
- Miller, `Run_ProgramAssignsAVariable_ItsCommandsSeeItAsMlrs`, exit 134 on a broken pipe: BL-789.
- Miller, 2 rows of `Run_InPlaceThatFails_MatchesMlr` with a URL: "Name a missing file with snip data -I as mlr does on Linux and macOS when it looks like a URL", filed by BL-704.
- eza, `DetailOptions_ShowWhatEachAdds_MatchesEza` with `-1 --total-size --sort=size -a .`: entries of equal size, which eza leaves in the directory's order: BL-644.
- jq, `MathBuiltins_ValuesThePlatformsAgreeOn_MatchesJq` with `cbrt` and the Bessel functions: BL-807.

The eza and jq rows passed in a container of the runner's Ubuntu version (26.04, not root, ext4), where the other 13 failed too.

**A wrong hash**, shown with the step's own commands in that container: one digit changed in ripgrep's hash and bat's line left at an older version, with the pinned `rg` and `bat` also on `PATH`. Only those two ended without a variable, each with a warning; the other six were set.

**Hashes.** All are the digests GitHub's release API gives. ripgrep, fzf, gdu, jq and Miller publish the same in a checksums file and eza in its release notes; fd and bat publish none. The Windows assets that `Get-UpstreamBinaries.ps1` had recorded on a lane's computer also match that API.

**Token.** The checkout no longer leaves one in `.git/config`. The job still has `contents: write` for its publishing step, which a malicious tool could reach on a push to `work/dark-factory`: BL-806 moves publishing to a job of its own.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 4bf8ca22 0acd094a ff2553df fd6aade7.
- 2026-12-23: Doing -> Done. The Linux Integration job compares fd, ripgrep, gdu, eza, bat, jq and Miller with their pinned releases, each checked against a hash in the workflow; its 15 failures have tasks.
