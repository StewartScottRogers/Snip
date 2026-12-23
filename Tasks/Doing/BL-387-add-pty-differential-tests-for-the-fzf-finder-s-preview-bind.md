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

- `FzfPreviewAndBindingTests` has 24 tests: the preview at `right`, `down`, `up` and `left` following the cursor; a hidden one shown, and shown then hidden, by `toggle-preview`; `preview-down` and `preview-page-down`; `--preview-window=wrap,+3/2,~1`; a coloured preview; a slow preview killed by movement; `select-all`; `change:first`; `start:reload`; `execute` reading an answer from the terminal; `execute-silent`; `become` with exit code 7; `transform-prompt`; `change-prompt`; `unbind` and `rebind`; `--history` over two runs, with the file's bytes; the `FZF_*`, `LINES` and `COLUMNS` variables a preview sees; `--listen` and `--listen-unsafe`.
- The one difference is `--listen`: snip still exits 2 with ADR-0161's message, as the Context says, and its line in `KnownDifferences.txt` says why. No other case differs, so no task was filed. The preview's variables are compared without `FZF_IDLE_TIME` and `FZF_IDLE_TIME_MS`, which depend on the machine's speed.
- No case waits a fixed time, and no shared `Interactive` file changed.
- Measured on Linux in a `mcr.microsoft.com/dotnet/sdk:10.0.405` container (4 processors), fzf 0.76.0 checked against its SHA-256: 40 of 40 runs of the class passed. The preview position check was then simplified to exact cells; after that the class passed once more, and the whole `Interactive` folder (86 tests) twice. With `change:first` taken out, its case fails, as it should. With `SNIP_UPSTREAM_FZF` unset on Windows all 24 end Inconclusive.
- No CI run has proved these tests yet, so the criterion stays unticked.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 64724b43.
- 2026-12-22: Doing -> Blocked. waiting for an Integration tests run on work/dark-factory that includes these tests; Claude can clear it
- 2026-12-22: Blocked -> Doing. Criteria at claim: 64724b43.
