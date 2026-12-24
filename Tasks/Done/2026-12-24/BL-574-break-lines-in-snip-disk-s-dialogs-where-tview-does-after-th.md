---
id: BL-574
title: Break lines in snip disk's dialogs where tview does (after the colon of C: too)
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Screen/StyledText.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Screen/StyledTextTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-574 — Break lines in snip disk's dialogs where tview does (after the colon of C: too)

## Goal

A long text in a dialog of snip disk's terminal UI wraps at the places gdu 6.0.0 wraps it.

## Context

Found in BL-536. For `Can't delete big.bin: open C:\Users\Stewart Rogers\...: The system cannot find the file specified.` the pinned gdu ends the first line after `open C:` and starts the next with `\Users\Stewart`; `StyledText.Wrap` ends it after `open` and starts the next with `C:\Users\Stewart`. tview v0.42.0 (MIT) breaks lines by the Unicode rules of rivo/uniseg; measure the pinned gdu in a pseudo-terminal for each kind of break ported. Delete only below a temporary folder made for it.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- BL-533: the path line of the listing wraps this way too. In 80 columns, for a path ending `snip-gdu-screens-otyqezwo.` and three more
  letters or digits, then `\tree\t`, gdu's line ended after `otyqezwo.` and snip's after `screens-`. `GduScreens` (Conformance/Gdu) passes over this
  difference by `ColumnsAfterPathCutOff`: remove that and the line in KnownDifferences.txt with this task.

Closed by BL-928 without building it, by the rule of ADR-0395: only where a long line breaks in a dialog differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Tests pin the wrapped lines of that text, and of a path with spaces, hyphens and slashes, as measured from the pinned gdu.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only where a long line breaks in a dialog differs.
