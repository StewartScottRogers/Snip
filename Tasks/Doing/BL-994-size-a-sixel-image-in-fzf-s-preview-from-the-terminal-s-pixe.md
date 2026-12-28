---
id: BL-994
title: Size a Sixel image in fzf's preview from the terminal's pixel height
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-443]
touches: [Shared/TerminalDevices, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary, Original/Fzf/Snip.Fzf.Terminal.UnitTests, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Preview]
requirement: none
created: 2026-12-27
completed:
---
# BL-994 — Size a Sixel image in fzf's preview from the terminal's pixel height

## Goal

On a Linux or macOS terminal that reports its height in pixels, a Sixel image in `snip fuzzy`'s preview that fits below text is drawn there, with the lines after it, as fzf 0.76.0 draws it.

## Context

BL-443 gives a Sixel image the preview's full height, which is what fzf does when the terminal reports no pixel height (Windows, and some terminals). Where `TIOCGWINSZ` gives `ws_ypixel`, fzf takes `ceil(sixelRows * 6 * terminalLines / pixelHeight)` rows, `sixelRows` being the `-` count of the sequence (`renderPreviewText`, `src/terminal.go`, MIT), moves below the image and goes on. snip then draws the frame of dashes for any image not on the first row, and leaves out the text after one on it. `Shared/TerminalDevices` reads the size through `stty`, which gives no pixels. fzf also passes `FZF_PREVIEW_*` pixel sizes and `pwindowSize` from the same value: check what a preview command is told. ADR-0537.

## Acceptance criteria

- [ ] A test in `Snip.Fzf.Render.UnitTests/Preview` pins a Sixel image below text that fits by its pixel rows, with the lines after it below the image, at the positions measured on the pinned fzf on a pseudo-terminal that reports a pixel height.
- [ ] The terminal's pixel height is read on Linux and macOS, with a test of the reading, and is zero where the system gives none.
- [ ] `Measure-CodeQuality.ps1` passes every gate for each library changed.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 3d2947b9 90cea46b 55c6bf00.
