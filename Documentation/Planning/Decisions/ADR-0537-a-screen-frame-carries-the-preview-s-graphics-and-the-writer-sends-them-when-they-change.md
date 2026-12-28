# ADR-0537: a screen frame carries the preview's graphics and the writer sends them when they change

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-443)

## Context

fzf 0.76.0 (`src/terminal.go`, `src/tui/light.go`, MIT) writes the Kitty, Sixel and iTerm2 sequences of a preview's output to the
terminal as it draws each line, between `ESC 7` and `ESC 8`, and only when their bodies are printable ASCII. It redraws the
preview's rows whole, which erases the image before. snip draws by comparing whole frames of text cells.

## Decision

- A `ScreenFrame` holds `ScreenPassThrough`s beside its cells: the cell, the sequence, the preview's rows and columns, and the
  number of the preview's drawing.
- `FzfFrameWriter` writes them after the cells, only when they differ from those on screen, and first draws every cell of their
  areas again, the unchanged blank ones too, so that an image does not outlive its preview.
- The preview pane gives a new number to each output it prints that differs from the last one, so moving in the list does not send
  an image again.
- Only the preview painter adds pass-throughs, and only what `FzfPreviewPassThroughs` found safe.
- A Sixel or iTerm2 image takes the preview's full height: in the first row it is sent, below it fzf's frame of dashes stands in
  its place. Where the terminal reports its height in pixels, a Sixel image takes the rows its pixels need instead (ADR-0543).
- No size limit is put on a sequence. fzf has none, and one that never ends is never sent.

## Consequences

- A redraw of unchanged output does not send its graphics again, where fzf sends those of the first line again.
- A test compares graphics as part of a frame; `AnsiScreen` skips them, so replaying bytes gives back the cells alone.
