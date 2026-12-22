---
id: BL-385
title: Add pty differential tests for the fzf finder's default screen, typing, accept and abort
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-384, BL-383]
touches: [Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfDefaultScreenTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-18
completed:
---
# BL-385 — Add pty differential tests for the fzf finder's default screen, typing, accept and abort

## Goal

Differential tests prove `snip fuzzy` draws and behaves as fzf 0.76.0 in the default layout: the first screen, typed queries, cursor keys, accept, abort and the exit codes.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). Runs the pinned fzf 0.76.0 and `snip fuzzy` through `PtyDriver` (BL-384) on the same candidates and keys, each in an `Interactive` test class; the assertion compares exit code, standard output bytes and the final screen cells (character, colour, attributes) of `AnsiScreen`, never raw bytes (ADR-0161). Linux only; Inconclusive elsewhere and when `SNIP_UPSTREAM_FZF` is unset. Where a screen differs because snip is wrong, fix it in the owning part by filing a task (do not widen this one); where it differs for a reason that stays, add a line to `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt` with the reason. Cases: the first screen with the five Fzf.md candidates at 80x24 and at 40x10; a typed query (`main`) and backspace; down, up and page keys; Enter (exit 0, selection on standard output); Esc and ctrl-c (130); no match then Enter (1); `-q main`; `-1` and `-0`; `--print-query`, `--expect=ctrl-a`, `--print0`; `-m` with Tab and shift-Tab and Enter (several lines); `--tac`; `--no-sort`; `--read0`; `--ansi` candidates with colour; an input that ends late (the loading marker); and the no-terminal run under `setsid` (exit code and standard error text of BL-383).

## Acceptance criteria

- [ ] `FzfDefaultScreenTests` has one test per case above, each green against fzf 0.76.0 on Linux in CI, or its difference recorded in `KnownDifferences.txt` with a reason.
- [ ] With `SNIP_UPSTREAM_FZF` unset every case ends Inconclusive; the test count and cases are listed in the task's Notes when done.

## Notes

BCL survey: none beyond the harness's `DifferentialHarness` and `PtyDriver`; all candidates are plain ASCII named after no real file, the terminal is 80x24 unless a case says 40x10.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f02a6137 724602bc.
