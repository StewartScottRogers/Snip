# ADR-0166 — fzf's borders are painted into the frame, and a label fzf starts left of the screen lands where the terminal leaves it

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-363)

## Context

`Snip.Fzf.Render` draws fzf 0.76.0's interactive finder into `ScreenFrame`s (ADR-0161). Every section (the
whole finder, list, input, header, footer, preview) has a border of one of fzf's styles with an optional
label, and the finder sits inside `--margin` and `--padding`. fzf draws a border with the light renderer
(`LightWindow.drawBorder`, `drawHLine`), prints a label with `Terminal.printLabel` and `printLabelAt`, and works
out margin and padding in `Terminal.adjustMarginAndPadding`. fzf prints straight to the terminal with
automatic wrapping off, so text it writes past a window's edge lands in the margin or overwrites the screen's
last column.

A label wider than its border placed by a positive `--border-label-pos` makes `printLabelAt` start it at a
negative column. When the window's left edge plus that column is below zero, fzf's renderer writes
`ESC[-nG`, which terminals ignore: the label starts where the cursor was, just right of the border line drawn
before it (measured with `--border --border-label=ABCDEFGHIJKLMNOPQRSTUVWXYZ --border-label-pos=5` on a
20-column screen: only `·` shows, in the last column).

## Decision

- **`Borders/` in `Snip.Fzf.Render` holds the border part.** `FzfBorderGlyphs` is `tui.MakeBorderStyle`;
  `FzfBorderEdges` is `BorderShape.HasTop` and the rest, with the lines and columns each side takes;
  `FzfBorderPainter.Paint` draws a border and its label into a frame and returns the rectangle inside;
  `FzfInsets.From` is `adjustMarginAndPadding` and gives the border's and the content's rectangles;
  `FzfLabelPosition.Parse` is `parseLabelPosition`.
- **Text is put into the frame as fzf's terminal shows it.** Graphemes go from their column rightwards,
  past the window's edge if fzf's would; the cursor stops on the screen's last column, so later graphemes
  overwrite it, and a wide grapheme that does not fit is dropped. Cells left of the screen are not drawn.
- **A label fzf would start left of the screen starts right of the border's last line**, at the window's
  right edge or the screen's last column, whichever is less: where fzf's ignored cursor movement leaves it.
  Every style that carries a label draws a full-width line last, so this is where fzf's cursor is.
  Column -1 is the exception (measured 2026-12-23, BL-433): fzf writes `ESC[0G`, which terminals read as the first column.
- **Labels are drawn without colours or tabs for now.** fzf's ANSI label printer (`--border-label` with
  escape sequences or tabs) needs the ANSI reader of `Snip.Fzf.Filter`; it is its own task.
- **Display widths come from `Snip.Fzf.Options`'s `FzfDisplayWidth`**, made public for this, so the finder
  counts columns one way.

## Consequences

The layout (ADR-0161's next part) places each section's window and calls `FzfBorderPainter.Paint` with that
section's style from `FzfBorderStyles` and colours from `FzfStyles`; the finder's own border goes in
`FzfInsets.BorderRectangle` and its sections in `FzfInsets.ContentRectangle`. Tests compare four frames
fzf drew, replayed through `AnsiScreen`, cell by cell outside the content.
