# Snip.Fzf.Terminal.UnitLibrary

The terminal seam of fzf's interactive finder (ADR-0161): everything above `IFzfTerminal` is pure,
and units drive `ScriptedTerminal`. Part of the fzf port behind `snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References only the BCL, `Snip.StandardStreams` and `Snip.TerminalDevices`: no other Snip project, not even `Snip.Fzf.Options`. Code that maps
  fzf's key names to `FzfKey` lives above this library (the keymap), not here.
- fzf is MIT (ADR-0003): `src/tui/` at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour.
- Each part has its own folder, described below, so lanes work side by side.
- `Model/` is the stable base every other part builds on. Add to it; change an existing member only as
  its own task.
- The real Unix and Windows terminals are `Snip.TerminalDevices` (ADR-0196); only what connects them is
  `[ExcludeFromCodeCoverage]`, with a justification. Everything else is held to the full gates.

## Model

- `IFzfTerminal`: `Size`, `ColourDepth` (`None` means no colour), `ReadEventAsync` (cancellable),
  `WriteAsync` (bytes as they are), `EnterRawMode` (a disposable scope that restores the mode).
- `FzfTerminalEvent` cases: `FzfKeyEvent` (key, `FzfKeyModifiers`, the `Rune` of a character key, the
  original bytes), `FzfMouseEvent`, `FzfResizeEvent`, `FzfCursorPositionEvent`,
  `FzfPasteModeReportEvent`, `FzfPasteEvent`. All
  compare by value; `FzfKeyEvent` compares its bytes one by one.
- `FzfKey` with modifiers names every fzf key: `ctrl-a` is `Character` `a` with `Ctrl`, `btab` and
  `shift-tab` are `Tab` with `Shift`. Rows and columns in events count from zero.
- `ScreenFrame` is a rows-by-columns grid of `ScreenCell` (grapheme, width, `CellStyle`), blank to start,
  equal to another frame when the size and every cell are equal. A wide grapheme (width 2) is followed by
  `ScreenCell.Continuation` (empty grapheme, width 0); `Put` writes both.
- `CellStyle` is foreground and background `TerminalColour` (default, ANSI 0-255, RGB) and
  `CellAttributes` (bold, dim, italic, underline, blink, reverse, strikethrough).
- `ScriptedTerminal` queues events (`Enqueue`), records each write and its size
  (`Writes`, `WrittenBytes`), raises resizes (`RaiseResize`) and refuses to enter raw mode twice.

## Screen

- `AnsiScreen` (an `IAnsiSequenceReceiver`, fed by `AnsiSequenceDecoder`) is a minimal VT emulator: it replays the
  bytes fzf 0.76.0 writes into a primary and an alternate `ScreenFrame` (`?1049`), so tests compare what is on screen,
  not raw bytes. It handles wrap (`?7`), cursor visibility (`?25`), synchronized output (`?2026`), cursor moves,
  erase, insert and delete lines, scroll regions, saved cursors, SGR, and CR, LF, BS and TAB. Queries, mouse and paste
  modes and every other sequence are skipped whole. A line feed does not return the carriage (the terminal runs
  `-onlcr`). A wide character takes two cells; a combining mark joins the cell before it.
- `AnsiSequenceDecoder` joins a character or sequence split across chunks; control strings end at BEL or `ESC \`;
  CAN and SUB abandon a sequence; one longer than `MaximumSequenceLength`, or malformed, is skipped whole.
- `SgrParser` applies SGR parameters to a `CellStyle` and splits text with SGR codes into `StyledRun`s (what
  header and footer lines need; the list, the preview and the filter read theirs through `Ansi/`). Unknown codes are ignored; a malformed `38` or `48` ends the parameters, as
  xterm does.
- A character is as wide as `Snip.TerminalDevices`' `TerminalCellWidth` says.

## Ansi

- `FzfAnsiEscapes` and `FzfAnsiState` read coloured text as fzf's `src/ansi.go` does, for filter, list and preview (ADR-0336).

## Output

- `FzfFrameWriter` turns the difference between the frame on screen and the next `ScreenFrame` into terminal bytes as
  fzf's light renderer does: one synchronized update per frame (`ESC[?2026h` to `l`), wrapping off, cursor hidden,
  then the cursor shown where the caller puts it. Only the changed span of each changed row is drawn; a row that now
  ends sooner gets `ESC[K`. Moves are relative (`ESC[nA`, `nB`, `nG`, CR), so a frame may start on any terminal row.
- The first frame, a frame of another size and the frame after `Invalidate` are drawn whole on a cleared screen
  (`ESC[J`). `EnterAlternateScreen` and `LeaveAlternateScreen` return their bytes and make the next frame whole;
  leaving resets the style first.
- `SgrSequence` always starts with a reset (`0`), then attributes, then colours: ANSI 0-7 as 30-37 (40-47), 8-15 as
  90-97 (100-107), 16-255 as `38;5;n`, RGB as `38;2;r;g;b`. With `TerminalColourDepth.None` (`--no-color`) only
  attributes are drawn; at other depths the frame's colour is written as given (theme's choice).
- Replaying the bytes through `AnsiScreen` gives the cells back. `PassThroughs` are written on change (ADR-0537).

## Input

- `FzfInputDecoder` turns VT bytes into `FzfTerminalEvent`s as fzf 0.76.0's `GetChar` does (`src/tui/light.go`),
  from `Decode(bytes)` and `DecodeExpired()`. It never sleeps: time comes from the injected `TimeProvider`, and a
  reader calls `DecodeExpired` after `TimeUntilExpiry`. `EscapeDelayFrom(ESCDELAY)` gives 100 ms when unset or not a
  number. A parser (`CharacterParser`, `EscapeSequenceParser`, `CsiKeyParser`, `MouseReportParser`,
  `TerminalReplyParser`) returns a `ParsedInput`; `InputFraming` decides where a sequence ends and whether more is due.
- Bytes may arrive in any pieces. A split UTF-8 character waits up to the escape delay for its last bytes and is
  joined when they come in time. A lone Escape is the Escape key once the delay passes, or Alt plus the next key if
  that comes sooner. A CSI or SS3 sequence with no final byte waits at least 100 ms, then at the next read; only its
  own bytes are dropped, never the new ones. An unknown sequence is dropped whole so the next key survives.
- A bracketed paste (`ESC[200~` to `ESC[201~`) arrives as one `FzfPasteEvent`, only once the end has come.
- Replies to fzf's startup queries become events: `ESC[row;colR` is `FzfCursorPositionEvent`; the paste-mode report
  `ESC[?2004;Ps$y` is `FzfPasteModeReportEvent`. A malformed, broken off or endless one is dropped, never typed into the
  query, which differs from fzf on purpose (ADR-0231). SGR mouse reports become `FzfMouseEvent`; double clicks are the keymap's, which holds
  the clock.
- Spellings measured on fzf 0.76.0: byte 8 is `ctrl-backspace` (fzf's ctrl-h), 127 is `backspace`, `ESC` 8 is
  `ctrl-alt-backspace`, and `ESC` CR is `ctrl-alt-m`, which is how fzf names alt-enter (there is no alt-enter key).
  A byte that is not valid UTF-8, or U+FFFD, is `Escape`, one byte at a time.

## Inline

- `FzfStartupQuery` sends the startup queries (`ESC[6n ESC[?2004$p ESC[6n`), full screen too, and waits up to
  `FzfInlineScope.QueryTimeout` (500 ms) on the injected `TimeProvider`. With `TERM_PROGRAM=Apple_Terminal` it sends
  one `ESC[6n` only, and paste mode ends off.
- `FzfInlineScope` is fzf's `--height` `Init` and `Close`: the startup queries; a line feed per line after the first (the
  terminal scrolls when there is no room), `ESC[J`, mouse and paste modes on, back up to the first line, and with the
  mouse on one more `ESC[6n` for `AreaTopRow`. `FzfInlineOptions.Lines` is already resolved (`FzfSizes`). No answer
  turns the mouse off; keys read during a wait are `PendingEvents`. `EndAsync(cursorFrameRow)` erases the lines (or
  `ESC8` with `--no-clear`) and turns the mouse off; paste mode ends on when the first paste mode report
  before the second cursor report said it was on (`WasPasteModeOn`), else off.

## Platform

- `FzfTerminalFactory.Open` gives `FzfTerminalOpened` (raw mode on; dispose it) or `FzfTerminalUnavailable`
  (ADR-0169). `ControllingTerminal` holds every rule over an `ITerminalDevice` of `Snip.TerminalDevices`.
- To run a command on the terminal: end the pending read, dispose the `EnterRawMode` scope, run, enter again.
- Off Windows a write to any `Console` stream makes .NET send `ESC[?1h ESC=`: open standard output and error with
  `FzfStandardStreams`, a thin name for `Snip.StandardStreams` (ADR-0180, ADR-0185).
