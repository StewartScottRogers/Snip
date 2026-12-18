# Snip.Fzf.Terminal.UnitLibrary

The terminal seam of fzf's interactive finder (ADR-0161): everything above `IFzfTerminal` is pure,
and units drive `ScriptedTerminal`. Part of the fzf port behind `snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References nothing but the BCL: no other Snip project, not even `Snip.Fzf.Options`. Code that maps
  fzf's key names to `FzfKey` lives above this library (the keymap), not here.
- fzf is MIT (ADR-0003): `src/tui/` at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour.
- Folders, one per task so lanes work side by side: `Model/` (BL-394) holds the seam and the data model;
  the input decoder, `AnsiScreen`, frame writer, inline mode and the real terminals go in sibling folders.
- `Model/` is the stable base every other part builds on. Add to it; change an existing member only as
  its own task.
- The only code that touches the console is the real Unix and Windows terminals, behind
  `[ExcludeFromCodeCoverage]` with a justification. Everything else is held to the full gates.

## Model

- `IFzfTerminal`: `Size`, `ColourDepth` (`None` means no colour), `ReadEventAsync` (cancellable),
  `WriteAsync` (bytes as they are), `EnterRawMode` (a disposable scope that restores the mode).
- `FzfTerminalEvent` cases: `FzfKeyEvent` (key, `FzfKeyModifiers`, the `Rune` of a character key, the
  original bytes), `FzfMouseEvent`, `FzfResizeEvent`, `FzfCursorPositionEvent`, `FzfPasteEvent`. All
  compare by value; `FzfKeyEvent` compares its bytes one by one.
- `FzfKey` with modifiers names every fzf key: `ctrl-a` is `Character` `a` with `Ctrl`, `btab` and
  `shift-tab` are `Tab` with `Shift`. Rows and columns in events count from zero.
- `ScreenFrame` is a rows-by-columns grid of `ScreenCell` (grapheme, width, `CellStyle`), blank to start,
  equal to another frame when the size and every cell are equal. A wide grapheme (width 2) is followed by
  `ScreenCell.Continuation` (empty grapheme, width 0); `Put` writes both.
- `CellStyle` is foreground and background `TerminalColour` (default, ANSI 0-255, RGB) and
  `CellAttributes` (bold, dim, italic, underline, blink, reverse, strikethrough).
- `ScriptedTerminal` queues events (`Enqueue`), records each write with the size at the time
  (`Writes`, `WrittenBytes`), raises resizes (`RaiseResize`) and refuses to enter raw mode twice.
