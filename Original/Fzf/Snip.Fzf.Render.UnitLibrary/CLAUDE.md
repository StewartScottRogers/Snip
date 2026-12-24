# Snip.Fzf.Render.UnitLibrary

Draws fzf's interactive finder (ADR-0161): theme, borders, layout, list, input, info, header, footer and
preview, as pure functions from what each section shows to `ScreenFrame` pieces. Part of the fzf port behind
`snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References `Snip.Fzf.Options` (typed option values, `FzfDisplayWidth`) and `Snip.Fzf.Terminal` (the frame
  model); `Snip.Fzf.Session` only when a section needs it. Never the console, never a clock (inject a
  `TimeProvider` where a spinner needs one).
- fzf is MIT (ADR-0003): `src/terminal.go` and `src/tui/` at v0.76.0 may be translated; the pinned fzf 0.76.0
  decides behaviour. Measure a frame on a pseudo-terminal (`script` in WSL, `stty rows R cols C -onlcr`) and
  read its cells through `AnsiScreen` before pinning a style or a layout.
- One folder per part, so lanes work side by side: `Theme/` (BL-362); borders, layout and each section in
  their own sibling folders.
- No big render-state type: each section renderer owns a small input record of exactly what it draws and
  takes `FzfStyles`.

## Theme

- `FzfStyles.From(options, readEnvironmentVariable, depth)` or `FzfStyles.Resolve(FzfTheme, depth,
  FzfStyleSettings)` gives every `tui.Col*` pair of fzf as a `CellStyle` (`Prompt`, `ListText`, `Match`,
  `CurrentText`, `Gutter`, `Border`, `PreviewText`, ...), plus `Nth`, `NthCurrent`, `NthSelected`, `Nomatch` and
  `AltBackground` as fzf colour attributes for the list renderer to merge.
- `FzfThemeResolver` translates `tui.InitTheme`; `ThemeStyleConversion` translates `initPalette`'s `pair` and
  the light renderer's attribute codes; `ThemeColour` is `tui.ColorAttr` with fzf's `BoldForce` bit.
- `FzfStyleSettings` holds what `InitTheme` reads besides the theme: `--bold`/`--no-bold`, `--black`, and
  whether the input and header have sections of their own and the header and footer borders are inline (the
  layout's to set).
- The colour depth only picks the default scheme (`dark` from 256 colours up, `16` below). Measured: fzf
  0.76.0 sends an RGB colour as RGB under `TERM=xterm` too, so colours are never lowered to the depth.

## Borders

- `Borders/` (BL-363, ADR-0166): `FzfBorderPainter.Paint(frame, window, FzfBorder)` draws a section's border
  (`tui.MakeBorderStyle`'s characters in `FzfBorderGlyphs`, sides from `FzfBorderEdges`) and its label, and returns
  the rectangle inside. The left side is its character and a space, the right side a space and its character, both
  in the border's style.
- `FzfInsets.From(screen, border, margin, padding)` is `adjustMarginAndPadding`: percentages of the screen rounded
  down, the border's sides added to the margin, both shrunk in proportion below `MinimumWidth` and
  `MinimumHeight`; `BorderRectangle` and `ContentRectangle` place the finder.
- `FrameText.Print` puts text as fzf's terminal shows it with wrapping off: past a window's edge, overwriting the
  screen's last column. A label fzf starts in column -1 lands in the first column, one further left just past the
  line it is on (ADR-0166).
- `Labels/FzfBorderLabelPrinter` prints a label with its colour codes over the label style and its tabs expanded, through
  `Sections/FzfLabelText`; only a label without either ends with the ellipsis when cut. Set `FzfBorderLabel.Tabstop` and
  `Colored` from the options: they default to 8 and on.
- Display widths come from `Snip.Fzf.Options.FzfDisplayWidth`; never copy it.

## Layout

- `Layout/` (BL-364): `FzfScreenLayout.Compute(screen, FzfLayoutSettings)` translates `resizeWindows` for the first
  frame: each section's `FzfSection` (its border window for `FzfBorderPainter`, and the content window fzf draws text
  in, which can differ from the border's inside), null for a section drawn inside the list (`InputLinesInList`,
  `HeaderLinesInList`). `FzfLayoutSettings.From(options, platformDefault)` reads the options; header, footer and
  header visibility can be changed with `with` as actions change them.
- `FzfFinderHeight.Rows(terminalRows, settings)` is `maxHeightFunc` with the `--min-height=N+` sum; an adaptive
  `~` height gives its most (shrinking to the items is the session's).
- `FzfSectionShapes` resolves borders as `postProcessOptions` and `NewTerminal` do; header lines' `None` stands for
  fzf's phantom border. Every rectangle in the tests was measured on fzf 0.76.0's screen first.
- `FzfSeparatorAndScrollbar` (BL-434) folds `--separator`, `--scrollbar` and `--style` for the layout, info line and
  preview; `FzfAdvancedListSettings` folds the list's scroll bar itself, by the same rules.

## List

- `List/` (BL-365) holds what a drawn row is made of: items, styles, colours, cuts and the row writer. `ListAdvanced/` draws the rows.
- `FzfHorizontalScroll` cuts text to its columns and `FzfColouredTextWriter` writes it with its styles and tabs, for the list and for
  the prompt, labels, header and footer in `Sections/`.
- `FzfListSettings.From(options, readEnvironmentVariable)` reads the options.
- `FzfListItem.FromAnsi` reads `--ansi` text through `FzfAnsiTextReader`, as fzf's `extractColor` does, from the colours the lines before
  left open; the colour codes themselves are read by `Snip.Fzf.Terminal/Ansi`. `FzfListItem.LineFills`
  holds the backgrounds `ESC[K` fills the rest of a line with, by the rune index after the line's end; a fill wins over
  `--highlight-line`.
- `strip` (`--color=fg:strip`): `FzfStyles.Stripping` says which list text drops its own `--ansi` colours, and
  `FzfRowPalette.Stripped` holds the styles that replace them.
- `--bold`'s forced bold is lost where `regular` merges over it.

## ListAdvanced

- `ListAdvanced/` (BL-366): `FzfAdvancedListPainter.Paint` draws the finder's list: wrapped and multi-line results, gaps,
  frozen fields, the scroll bar, jump labels and raw mode. `FzfItemRowPainter` is the one painter of a result.
- `FzfAdvancedListSettings.From(options, readEnvironmentVariable)` reads the options, the plain list's in `List`. Results span
  lines at their line feeds only with `--read0`.
- `FzfAdvancedListView` is what shows: the `FzfAdvancedListItem`s from the scroll offset on, the cursor, and the totals that
  size the scroll bar. Give an item its `Fields` when fields are frozen, and `IsMatched = false` for a raw-mode line that
  does not match.
- `FzfItemLineCounter` counts the lines results take (`Of`, `Average`, `WrapColumns`), for scrolling and the scroll bar.

## Sections

- `Sections/` (BL-367) draws everything around the list. Each painter takes `FzfListSettings` and `FzfStyles`, all but the header's
  and footer's a `From(options)` settings record too, and paints where the `FzfScreenLayout` says (its own section, or
  lines inside the list).
  Order: `FzfSectionBorderPainter` (`PaintList`, then `Paint`), `FzfInputPainter`, `FzfInfoPainter`, `FzfHeaderPainter`, `FzfFooterPainter`.
- `FzfInputPainter.Paint` returns `FzfPaintedInput`: the cursor, the scroll offset to pass back in the next `FzfInputView`,
  and the end column `FzfInfoView.InputEndColumn` needs for an inline counter.
- `FzfInfoView.CounterText` is fzf's own info text, also `--info-command`'s `FZF_INFO`; the command's output goes in
  `CommandOutput`. Redraw every `FzfInfoPainter.SpinnerInterval` while reading.
- `FzfScreenLayout.HasSeparator` and `ScrollbarColumns` (`barCol`) come from the layout.
- Resolve `FzfStyles` with `HasInputWindow` and `HasHeaderWindow` set from the layout's borders, or `input-bg` and
  `header-bg` do not apply. Header, footer, prompt and label colour codes show without `--ansi`.
- `Sections/Inline/` (BL-433): `PaintList` draws the list's border, then through `FzfInlineSectionPainter` the separators, labels
  and side colours of the `inline` sections (`FzfScreenLayout.InlineSections`, outermost first in each stack), then the list's label,
  which takes the background of the section next to its line.
