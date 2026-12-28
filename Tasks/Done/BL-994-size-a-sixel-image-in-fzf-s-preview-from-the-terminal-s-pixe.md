---
id: BL-994
title: Size a Sixel image in fzf's preview from the terminal's pixel height
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-443]
touches: [Shared/TerminalDevices, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary, Original/Fzf/Snip.Fzf.Terminal.UnitTests, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Finder.UnitTests/Preview, Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Fzf.md, Documentation/Planning/Decisions, Snip.slnx]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-994 — Size a Sixel image in fzf's preview from the terminal's pixel height

## Goal

On a Linux or macOS terminal that reports its height in pixels, a Sixel image in `snip fuzzy`'s preview that fits below text is drawn there, with the lines after it, as fzf 0.76.0 draws it.

## Context

BL-443 gives a Sixel image the preview's full height, which is what fzf does when the terminal reports no pixel height (Windows, and some terminals). Where `TIOCGWINSZ` gives `ws_ypixel`, fzf takes `ceil(sixelRows * 6 * terminalLines / pixelHeight)` rows, `sixelRows` being the `-` count of the sequence (`renderPreviewText`, `src/terminal.go`, MIT), moves below the image and goes on. snip then draws the frame of dashes for any image not on the first row, and leaves out the text after one on it. `Shared/TerminalDevices` reads the size through `stty`, which gives no pixels. fzf also passes `FZF_PREVIEW_*` pixel sizes and `pwindowSize` from the same value: check what a preview command is told. ADR-0537.

## Acceptance criteria

- [x] A test in `Snip.Fzf.Render.UnitTests/Preview` pins a Sixel image below text that fits by its pixel rows, with the lines after it below the image, at the positions measured on the pinned fzf on a pseudo-terminal that reports a pixel height.
- [x] The terminal's pixel height is read on Linux and macOS, with a test of the reading, and is zero where the system gives none.
- [x] `Measure-CodeQuality.ps1` passes every gate for each library changed.

## Notes

- Measured on fzf 0.76.0 (linux_amd64) in a tmux 3.4 pane reporting 320 pixels of height, in a container: 9 cases, screens
  the same as `snip fuzzy`. ADR-0543.
- A preview command is told nothing of pixels: fzf 0.76.0 sets no environment variable for them.
- `touches` widened (no task in Doing names these files): a finder test, the new `Snip.TerminalDevices.IntegrationTests`
  (checks the arm64 macOS `ioctl` call, which no lane can run) with its `Snip.slnx` line, the ADR and two documents.
- The integration tests were skipped on Windows and not run locally on Linux or macOS; CI runs them.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 3d2947b9 90cea46b 55c6bf00.
- 2026-12-27: Doing -> Done. snip fuzzy sizes a Sixel image in the preview from the terminal's pixel height as fzf 0.76.0 does (ADR-0543); quality gates pass for the four libraries changed.
