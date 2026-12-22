---
id: BL-368
title: Draw fzf's preview window in Snip.Fzf.Render: text, wrap, scroll, labels and ANSI colours
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-362, BL-364, BL-350, BL-391]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-368 — Draw fzf's preview window in Snip.Fzf.Render: text, wrap, scroll, labels and ANSI colours

## Goal

`FzfPreviewPainter` draws a preview command's output into the preview rectangle: its lines with ANSI colours, wrapped or cut, scrolled by an offset, with `~N` fixed header lines, `follow`, a `--preview-label` and `--preview-border`.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure a frame on a pseudo-terminal and compare through AnsiScreen (ADR-0161) before pinning it. Translate the preview drawing of `src/terminal.go` (`printPreview`, the offset and `+SCROLL/DENOM` evaluation, `--preview-wrap-sign`, `wrap` and `cycle`, tab expansion, control characters shown as fzf shows them, `\r` handling, the "preview window too small" cases) and the escape handling of preview text (`SgrParser`, BL-350; unsupported escapes dropped as fzf does, measured). The preview's own size and position come from `FzfScreenLayout` and the spec from `FzfPreviewWindowSpec` (BL-391). This task draws text it is given; running commands is the Finder's preview runner, BL-380.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests/Preview` pin: plain text, ANSI colours, a line longer than the window with and without `wrap`, scroll offsets (fixed, and from the item line `+{2}`), `~2` header lines, `follow`, a label, and an empty preview; two cases are compared with frames measured on the pinned fzf through `AnsiScreen`.
- [x] `dotnet build Snip.Fzf.Render.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo`, `FzfDisplayWidth` from Snip.Fzf.Options; pure functions from inputs to `ScreenFrame` pieces; inject `TimeProvider` where a spinner needs the time.

- Measured 83 previews on fzf 0.76.0 in WSL and compared each cell by cell through `AnsiScreen`: 80 match. The other three differ only in cells with `58;...` or `4:N`, which `AnsiScreen` misreads (BL-431). Four captures are kept in `FzfPreviewCaptures`; the other expected rows in the tests were read from the rest.
- `SgrParser` is not used for the preview: fzf's `interpretCode` differs from it on 6, `58`, `ESC[K`, a colour cut short and components past 255, so `FzfPreviewSgr` translates it.
- `FzfPreviewPainter.Paint` returns whether the preview is scrollable, which BL-380's scroll actions need. BL-380 sets `IsUnchanged` when the output, version and offset are those last drawn: fzf then shows `1/3` even for three lines that fit (measured).
- For BL-380: the clear-screen handling of `clearCode` and the spinner's timing belong to the runner; the painter takes the spinner's character.
- Images, links and underline styles are not drawn, since a cell cannot hold them (BL-431, BL-432). Coloured labels are BL-411's.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 188ed28b 1c293723.
- 2026-12-21: Doing -> Done. FzfPreviewPainter draws fzf's preview window and FzfPreviewScrolling gives its offsets, matching previews measured on fzf 0.76.0
