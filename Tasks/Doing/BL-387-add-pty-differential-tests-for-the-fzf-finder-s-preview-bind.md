---
id: BL-387
title: Add pty differential tests for the fzf finder's preview, bindings, execute and history
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-384, BL-383]
touches: [Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfPreviewAndBindingTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-18
completed:
---
# BL-387 — Add pty differential tests for the fzf finder's preview, bindings, execute and history

## Goal

Differential tests prove the preview window, key bindings, execute, become, reload and history behave as fzf 0.76.0's.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). Runs the pinned fzf 0.76.0 and `snip fuzzy` through `PtyDriver` (BL-384) on the same candidates and keys, each in an `Interactive` test class; the assertion compares exit code, standard output bytes and the final screen cells (character, colour, attributes) of `AnsiScreen`, never raw bytes (ADR-0161). Linux only; Inconclusive elsewhere and when `SNIP_UPSTREAM_FZF` is unset. Where a screen differs because snip is wrong, fix it in the owning part by filing a task (do not widen this one); where it differs for a reason that stays, add a line to `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt` with the reason. Cases: `--preview 'echo {}'` at `right`, `down`, `up`, `left` and `hidden` with `toggle-preview`, preview scrolling (`preview-down`, `preview-page-down`), `--preview-window=wrap,+3/2,~1`, an ANSI-coloured preview, a slow preview cancelled by movement; `--bind` with `ctrl-a:select-all`, `change:first`, `start:reload(...)`, `execute(...)`, `execute-silent(...)`, `become(...)` and its exit code, `transform-prompt`, `change-prompt`, `unbind` and `rebind`; `--history` with a temp file across two runs; `--listen` (snip exits 2 with ADR-0161's message: this one is expected to differ and is recorded in `KnownDifferences.txt`); the `FZF_*` variables a preview sees.

## Acceptance criteria

- [ ] `FzfPreviewAndBindingTests` has one test per case above, each green against fzf 0.76.0 on Linux in CI, or its difference recorded in `KnownDifferences.txt` with a reason (the `--listen` case included).

## Notes

BCL survey: none beyond the harness's `DifferentialHarness` and `PtyDriver`; all candidates are plain ASCII named after no real file, the terminal is 80x24 unless a case says 40x10.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 64724b43.
