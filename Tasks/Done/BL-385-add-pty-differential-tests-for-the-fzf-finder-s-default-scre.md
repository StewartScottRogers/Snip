---
id: BL-385
title: Add pty differential tests for the fzf finder's default screen, typing, accept and abort
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-384, BL-383, BL-553, BL-552]
touches: [Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfFinderCase.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfFinderComparer.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfScreenWaits.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyScript.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtySession.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfDefaultScreenTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-385 — Add pty differential tests for the fzf finder's default screen, typing, accept and abort

## Goal

Differential tests prove `snip fuzzy` draws and behaves as fzf 0.76.0 in the default layout: the first screen, typed queries, cursor keys, accept, abort and the exit codes.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). Runs the pinned fzf 0.76.0 and `snip fuzzy` through `PtyDriver` (BL-384) on the same candidates and keys, each in an `Interactive` test class; the assertion compares exit code, standard output bytes and the final screen cells (character, colour, attributes) of `AnsiScreen`, never raw bytes (ADR-0161). Linux only; Inconclusive elsewhere and when `SNIP_UPSTREAM_FZF` is unset. Where a screen differs because snip is wrong, fix it in the owning part by filing a task (do not widen this one); where it differs for a reason that stays, add a line to `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt` with the reason. Cases: the first screen with the five Fzf.md candidates at 80x24 and at 40x10; a typed query (`main`) and backspace; down, up and page keys; Enter (exit 0, selection on standard output); Esc and ctrl-c (130); no match then Enter (1); `-q main`; `-1` and `-0`; `--print-query`, `--expect=ctrl-a`, `--print0`; `-m` with Tab and shift-Tab and Enter (several lines); `--tac`; `--no-sort`; `--read0`; `--ansi` candidates with colour; an input that ends late (the loading marker); and the no-terminal run under `setsid` (exit code and standard error text of BL-383).

## Acceptance criteria

- [x] `FzfDefaultScreenTests` has one test per case above, each green against fzf 0.76.0 on Linux in CI, or its difference recorded in `KnownDifferences.txt` with a reason.
- [x] With `SNIP_UPSTREAM_FZF` unset every case ends Inconclusive; the test count and cases are listed in the task's Notes when done.

## Notes

BCL survey: none beyond the harness's `DifferentialHarness` and `PtyDriver`; all candidates are plain ASCII named after no real file, the terminal is 80x24 unless a case says 40x10.

- `touches` gained three shared files for BL-386 and BL-387, `FzfFinderCase` (arguments, size, candidates), `FzfFinderComparer` (runs both programs and compares) and `FzfScreenWaits` (count, current line, matched characters), and `PtyScript` and `PtySession`, whose `WaitForScreen` waits for a condition on the whole screen. No task in Doing names them.
- No case waits a fixed time. fzf draws the prompt, the count and the list at different moments, so each key is followed by a wait for the last change it causes.
- `FzfDefaultScreenTests` has 26 tests: the first screen (80x24, 40x10); a typed query; backspace; up and down; page keys over 30 lines at 40x10; Enter; abort (Esc, ctrl-c); Enter without a match; `-q main`; `-1` and `-0` settled by the query, and with two matches; `--print-query`, `--expect=ctrl-a` (ctrl-a and Enter), `--print0`; `-m` with Tab and shift-Tab; `--tac`; `--no-sort`; `--read0` with a line feed in a candidate; `--ansi`; an input that ends late; no controlling terminal under `setsid`.
- No difference from fzf 0.76.0 in any case, so `KnownDifferences.txt` is unchanged.
- Measured on Linux in a `mcr.microsoft.com/dotnet/sdk:10.0.405` container, the worktree mounted read-only and copied inside, fzf from `Get-UpstreamBinaries.ps1`. 2 of the first 16 runs of the suite failed in one test each: `snip fuzzy` sometimes loads for ever (BL-553). With BL-553's cause fixed in the container's copy only, 40 of 40 runs passed.
- CI cannot run these tests: the Integration tests workflow installs no fzf, so they end Inconclusive there (BL-552).
- BL-552 cleared that: in Integration tests run 51208386096 (commit 4b91242c) all 109 fzf integration tests, these 26 included, passed on Linux with none Inconclusive.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f02a6137 724602bc.
- 2026-12-22: Doing -> Blocked. The 26 tests are written and match fzf 0.76.0 in a Linux container, but the criterion asks for green in CI: CI has no fzf (BL-552), and snip fuzzy sometimes loads for ever (BL-553). Claude can clear both.
- 2026-12-22: Blocked -> Doing. Criteria at claim: f02a6137 724602bc.
- 2026-12-22: Doing -> Done. The fzf finder's default screen, typing, accept and abort match fzf 0.76.0 on Linux in CI.
