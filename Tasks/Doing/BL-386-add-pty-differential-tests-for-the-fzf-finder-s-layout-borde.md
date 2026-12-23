---
id: BL-386
title: Add pty differential tests for the fzf finder's layout, borders, colours and sections
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-384, BL-383, BL-445]
touches: [Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfLayoutTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-18
completed:
---
# BL-386 — Add pty differential tests for the fzf finder's layout, borders, colours and sections

## Goal

Differential tests prove the finder's layout options and styling match fzf 0.76.0's screen.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). Runs the pinned fzf 0.76.0 and `snip fuzzy` through `PtyDriver` (BL-384) on the same candidates and keys, each in an `Interactive` test class; the assertion compares exit code, standard output bytes and the final screen cells (character, colour, attributes) of `AnsiScreen`, never raw bytes (ADR-0161). Linux only; Inconclusive elsewhere and when `SNIP_UPSTREAM_FZF` is unset. Where a screen differs because snip is wrong, fix it in the owning part by filing a task (do not widen this one); where it differs for a reason that stays, add a line to `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt` with the reason. Cases: `--layout=reverse` and `reverse-list`; `--height=40%` and `--height=10` and `~` (inline, with the cursor position request answered); `--border` in each style with a `--border-label`; `--margin` and `--padding`; `--info=inline`, `right`, `hidden`; `--prompt`, `--pointer`, `--marker`, `--ghost`; `--header` and `--header-lines` with `--header-first`; `--footer`; `--style=full`; `--color=dark`, `light`, `bw`, `fg:1,bg:#102030`, `--no-color` and `NO_COLOR`; `--wrap`, `--gap`, `--scrollbar`; wide characters and a long candidate; a resize mid-run (the driver sets a new size and sends SIGWINCH).

## Acceptance criteria

- [ ] `FzfLayoutTests` has one test per case above, each green against fzf 0.76.0 on Linux in CI, or its difference recorded in `KnownDifferences.txt` with a reason.

## Notes

BCL survey: none beyond the harness's `DifferentialHarness` and `PtyDriver`; all candidates are plain ASCII named after no real file, the terminal is 80x24 unless a case says 40x10.

- From BL-445: fzf erases a `--height` screen when it exits, so an inline case that accepts or aborts compares blank frames. End its script with the program still open (a short `PtyScript.ExitTimeout`) and test the exit code apart. After `PtyScript.Resize`, wait for text only the new size can show.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 93140274.
