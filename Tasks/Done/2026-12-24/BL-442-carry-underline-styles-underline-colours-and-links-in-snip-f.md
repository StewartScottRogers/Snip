---
id: BL-442
title: Carry underline styles, underline colours and links in Snip.Fzf.Terminal's cells
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-368]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Output, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Screen, Original/Fzf/Snip.Fzf.Terminal.UnitTests, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview]
requirement: none
created: 2026-12-21
completed: 2026-12-24
---
# BL-442 — Carry underline styles, underline colours and links in Snip.Fzf.Terminal's cells

## Goal

A preview's (and `--ansi` line's) double, curly, dotted and dashed underlines, underline colours and OSC 8 links reach the terminal as fzf 0.76.0 sends them.

## Context

Found in BL-368. `CellStyle` holds one underline attribute and no underline colour or link, so `Snip.Fzf.Terminal/Ansi/FzfAnsiSgr.cs` draws every style as a plain underline and reads past `58;...` and `ESC]8;...`. fzf (MIT, ADR-0003) keeps them in `ansiState` (`src/ansi.go`) and writes them in `attrCodes`, `ulColorCode` and `LinkBegin` (`src/tui/light.go`). `SgrParser`, which `AnsiScreen` replays frames with, also misreads them: `58;5;3` becomes blinking and italic, and `4:2` is ignored, so measured frames holding them cannot be compared yet.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Since BL-594 a line of `snip fuzzy --ansi` begins in what the lines before left open (`FzfAnsiState.AfterLine`, ADR-0336); links and underline colours and styles must be carried the same way.

fzf passes a link's parameters and address on only when they hold no control character (`hasControlChar`).

Closed by BL-928 without building it, by the rule of ADR-0395: only the look of underlines and links in a preview differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Tests in `Snip.Fzf.Terminal.UnitTests` pin that `SgrParser` reads `4:0` to `4:5`, `58;5;N`, `58;2;R;G;B` and `59`, and that the frame writer writes them back as the pinned fzf does.
- A test in `Snip.Fzf.Render.UnitTests/Preview` compares a preview with a curly underline, an underline colour and an OSC 8 link with a frame measured on the pinned fzf.
- `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary,Snip.Fzf.Render.UnitLibrary` passes every gate.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the look of underlines and links in a preview differs.
