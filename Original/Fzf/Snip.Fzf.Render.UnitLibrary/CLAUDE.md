# Snip.Fzf.Render.UnitLibrary

Draws fzf's interactive finder (ADR-0161): theme, borders, layout, list, input, info, header, footer and
preview, as pure functions from what each section shows to `ScreenFrame` pieces. Part of `snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References `Snip.Fzf.Options` (typed option values; `FzfDisplayWidth`, never to be copied) and `Snip.Fzf.Terminal` (the frame
  model); `Snip.Fzf.Session` only when a section needs it. Never the console, never a clock (inject a
  `TimeProvider` where a spinner needs one).
- fzf is MIT (ADR-0003): `src/terminal.go` and `src/tui/` at v0.76.0 may be translated; the pinned fzf 0.76.0
  decides behaviour. Measure a frame on a pseudo-terminal (`script` in WSL, `stty rows R cols C -onlcr`) and
  read its cells through `AnsiScreen` before pinning a style or a layout.
- One folder per part, so lanes work side by side.
- No big render-state type: each renderer takes `FzfStyles` and a small record of exactly what it draws.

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
- The colour depth only picks the default scheme (`dark` from 256 colours up, `16` below). Colours are
  never lowered to it: fzf sends RGB under `TERM=xterm` too (measured).

## Borders

- `Borders/` (ADR-0166): `FzfBorderPainter.Paint(frame, window, FzfBorder)` draws a section's border
  (`tui.MakeBorderStyle`'s characters in `FzfBorderGlyphs`, sides from `FzfBorderEdges`) and its label, and returns
  the rectangle inside. Each side is its character and a space within it, in the border's style.
- `FzfInsets.From(screen, border, margin, padding)` is `adjustMarginAndPadding`: percentages of the screen rounded
  down, the border's sides added to the margin, both shrunk in proportion below `MinimumWidth` and
  `MinimumHeight`; `BorderRectangle` and `ContentRectangle` place the finder.
- `FrameText.Print` puts text as fzf's terminal shows it with wrapping off: past a window's edge, overwriting the
  screen's last column. A label fzf starts in column -1 lands in the first column, one further left just past the
  line it is on (ADR-0166).
- `Labels/FzfBorderLabelPrinter` prints a label with its colour codes over the label style and its tabs expanded, through
  `Sections/FzfLabelText`; only a label without either ends with the ellipsis when cut. Set `FzfBorderLabel.Tabstop` and
  `Colored` from the options: they default to 8 and on.

## Layout

- `Layout/`: `FzfScreenLayout.Compute(screen, FzfLayoutSettings)` translates `resizeWindows` for the first
  frame: each section's `FzfSection` (its border window for `FzfBorderPainter`, and the content window fzf draws text
  in, which can differ from the border's inside), null for a section drawn inside the list (`InputLinesInList`,
  `HeaderLinesInList`). `FzfLayoutSettings.From(options, platformDefault)` reads the options; header, footer and
  header visibility can be changed with `with` as actions change them.
- `FzfFinderHeight.Rows(terminalRows, settings)` is `maxHeightFunc` with the `--min-height=N+` sum; `~` gives its most
  (the session shrinks it).
- `FzfSectionShapes` resolves borders as `postProcessOptions` and `NewTerminal` do; header lines' `None` stands for
  fzf's phantom border.
- `FzfSeparatorAndScrollbar` folds `--separator`, `--scrollbar` and `--style` for the layout, info line and
  preview; `FzfAdvancedListSettings` folds the list's scroll bar itself, by the same rules.

## List

- `List/` holds what a row is made of: items, styles, colours, cuts and the row writer. `ListAdvanced/` draws it.
- `FzfHorizontalScroll` cuts text to its columns and `FzfColouredTextWriter` writes it with its styles and tabs, for the list
  and for `Sections/`.
- `FzfListSettings.From(options, readEnvironmentVariable)` reads the options.
- `FzfListItem.FromAnsi` reads `--ansi` text through `FzfAnsiTextReader`, as fzf's `extractColor` does, from the colours the lines before
  left open; the colour codes themselves are read by `Snip.Fzf.Terminal/Ansi`. `FzfListItem.LineFills`
  holds the backgrounds `ESC[K` fills the rest of a line with, by the rune index after the line's end; a fill wins over
  `--highlight-line`.
- `strip` (`--color=fg:strip`): `FzfStyles.Stripping` says which list text drops its own `--ansi` colours, and
  `FzfRowPalette.Stripped` holds the styles that replace them.
- `--bold`'s forced bold is lost where `regular` merges over it.

## ListAdvanced

- `FzfAdvancedListPainter.Paint` draws the finder's list: wrapped and multi-line results, gaps,
  frozen fields, the scroll bar, jump labels and raw mode. `FzfItemRowPainter` is the one painter of a result.
- `FzfAdvancedListSettings.From(options, readEnvironmentVariable)` reads the options, the plain list's in `List`. Results span
  lines at their line feeds only with `--read0`.
- `FzfAdvancedListView` is what shows: the `FzfAdvancedListItem`s from the scroll offset on, the cursor, and the totals that
  size the scroll bar. Give an item its `Fields` when fields are frozen, and `IsMatched = false` for a raw-mode line that
  does not match.
- `FzfItemLineCounter` counts the lines results take, for scrolling and the scroll bar.

## Preview

- `FzfPreviewPainter.Paint` draws the border, label, `~N` header, lines, scrollbar, and the spinner and position or `Loading ..`, and
  returns whether the preview is scrollable.
- `FzfPreviewScrolling` gives the offsets. `FzfPreviewView.Lines` go in as the command wrote them.
- Set `FzfPreviewView.IsUnchanged` on a redraw of the same output: fzf then takes several lines for scrollable even when they fit.
- `FzfAnsiSgr` and `FzfAnsiEscapes` (`Snip.Fzf.Terminal/Ansi`) translate `src/ansi.go`, from which `SgrParser` differs.
- Kitty, Sixel and iTerm2 graphics become `ScreenFrame.PassThroughs` (ADR-0537), sent again when `FzfPreviewView.Print` changes.
  A Sixel image takes the rows its pixels need where `FzfPreviewSettings.TerminalSize` has a pixel height (ADR-0543).
- Links, and underline styles and colours (BL-442), are not drawn: every underline is plain.

## Sections

- `Sections/` draws all around the list. Each painter takes `FzfListSettings` and `FzfStyles`, all but the header's and
  footer's a `From(options)` record too, and paints where `FzfScreenLayout` says (its own section, or lines in the list).
  Order: `FzfSectionBorderPainter` (`PaintList`, then `Paint`), `FzfInputPainter`, `FzfInfoPainter`, `FzfHeaderPainter`, `FzfFooterPainter`.
- `FzfInputPainter.Paint` returns `FzfPaintedInput`: the cursor, the scroll offset to pass back in the next `FzfInputView`,
  and the end column `FzfInfoView.InputEndColumn` needs for an inline counter.
- `FzfInfoView.CounterText` is fzf's own info text, also `--info-command`'s `FZF_INFO`; the command's output goes in
  `CommandOutput`. Redraw every `FzfInfoPainter.SpinnerInterval` while reading.
- `FzfScreenLayout.HasSeparator` and `ScrollbarColumns` (`barCol`) come from the layout.
- Resolve `FzfStyles` with `HasInputWindow` and `HasHeaderWindow` set from the layout's borders, or `input-bg` and
  `header-bg` do not apply. Header, footer, prompt and label colour codes show without `--ansi`.
- `Sections/Inline/`: `PaintList` draws the list's border, then through `FzfInlineSectionPainter` the separators, labels
  and side colours of the `inline` sections (`FzfScreenLayout.InlineSections`, outermost first in each stack), then the list's label,
  which takes the background of the section next to its line.
