---
id: BL-454
title: Work out fzf's preview scrolling in one place for Snip.Fzf.Actions and Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-374, BL-368]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Actions.UnitTests/Preview, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview]
requirement: none
created: 2026-12-21
completed:
---
# BL-454 — Work out fzf's preview scrolling in one place for Snip.Fzf.Actions and Snip.Fzf.Render

## Goal

fzf's rules for where a preview starts and how it scrolls are written once, in `FzfPreviewScrolling` of Snip.Fzf.Render, which Snip.Fzf.Actions already references.

## Context

BL-368 and BL-374 ran side by side and each translated `evaluateScrollOffset` and `scrollPreviewTo` of fzf 0.76.0 (`src/terminal.go`, MIT, ADR-0003). The copies in Snip.Fzf.Actions are `FzfPreviewScrollStart.Evaluate` and the arithmetic of `FzfPreviewText.ScrollTo`; those in Snip.Fzf.Render are `FzfPreviewScrolling.Initial`, `ScrolledTo` and `ShowsEnd`. `FzfPreviewScrolling`'s constructor also takes the painter's settings and the width, which only `Following` uses and which `FzfPreviewWindow` does not have. Both libraries also have a public `FzfPreviewSettings`, so the finder, which uses both, needs one of them renamed. Do this before BL-380 uses either.

## Acceptance criteria

- [ ] `FzfPreviewScrollStart` is gone, `FzfPreviewText.ScrollTo` asks `FzfPreviewScrolling` for the offset, and the existing `FzfPreviewScrollActionTests` and scroll-start cases still pass with the same expected values.
- [ ] Only one public type in the fzf libraries is named `FzfPreviewSettings`.
- [ ] `dotnet build -warnaserror` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary,Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

None.

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: e9a38093 f2651113 11051a1d.
