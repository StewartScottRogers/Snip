---
id: BL-454
title: Work out fzf's preview scrolling in one place for Snip.Fzf.Actions and Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-374, BL-368]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Actions.UnitTests/Preview, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-21
completed: 2026-12-21
---
# BL-454 — Work out fzf's preview scrolling in one place for Snip.Fzf.Actions and Snip.Fzf.Render

## Goal

fzf's rules for where a preview starts and how it scrolls are written once, in `FzfPreviewScrolling` of Snip.Fzf.Render, which Snip.Fzf.Actions already references.

## Context

BL-368 and BL-374 ran side by side and each translated `evaluateScrollOffset` and `scrollPreviewTo` of fzf 0.76.0 (`src/terminal.go`, MIT, ADR-0003). The copies in Snip.Fzf.Actions are `FzfPreviewScrollStart.Evaluate` and the arithmetic of `FzfPreviewText.ScrollTo`; those in Snip.Fzf.Render are `FzfPreviewScrolling.Initial`, `ScrolledTo` and `ShowsEnd`. `FzfPreviewScrolling`'s constructor also takes the painter's settings and the width, which only `Following` uses and which `FzfPreviewWindow` does not have. Both libraries also have a public `FzfPreviewSettings`, so the finder, which uses both, needs one of them renamed. Do this before BL-380 uses either.

## Acceptance criteria

- [x] `FzfPreviewScrollStart` is gone, `FzfPreviewText.ScrollTo` asks `FzfPreviewScrolling` for the offset, and the existing `FzfPreviewScrollActionTests` and scroll-start cases still pass with the same expected values.
- [x] Only one public type in the fzf libraries is named `FzfPreviewSettings`.
- [x] `dotnet build -warnaserror` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary,Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

- `FzfPreviewScrolling` now takes only the layout and the height; `Following` takes the painter's settings and the width. The settings of Snip.Fzf.Actions are renamed `FzfPreviewWindowSettings`, as `FzfPreviewWindow` is made from them.
- Added the Actions `CLAUDE.md` to `touches` for the sentence that says where the offsets are worked out; no task in Doing touched it.
- The two copies disagreed only near the largest `int`. Measured on fzf 0.76.0 (`seq 100`, tmux, 2026-12-21): `change-preview-window(cycle,+2147483640)` shows `40/100`, `~2000000000` shows `2000000001/100` and `~2147483647` shows `2147483648/100`. The Actions copy gave those offsets; the Render copy overflowed on the first and cut the header lines to 1073741823. fzf's answers are kept and tested, and the painter's position and scrollbar arithmetic no longer overflow there.
- Header lines above 2147483647 are still cut to that, as before in both copies.

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: e9a38093 f2651113 11051a1d.
- 2026-12-21: Doing -> Done. fzf's preview start and scroll offsets are worked out only in FzfPreviewScrolling, and one public type is named FzfPreviewSettings
