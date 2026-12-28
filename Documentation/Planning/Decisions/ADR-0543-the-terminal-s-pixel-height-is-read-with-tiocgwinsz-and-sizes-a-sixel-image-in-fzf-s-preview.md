# ADR-0543: the terminal's pixel height is read with TIOCGWINSZ, and sizes a Sixel image in fzf's preview

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-994)

## Context

Where the terminal reports a pixel height, fzf 0.76.0 takes a Sixel image for `ceil(bands * 6 * terminalRows / pixelHeight)` rows,
`bands` being the `-` count of its sequence, and draws on below it (`renderPreviewText`, `src/terminal.go`, MIT). It reads the
height with `ioctl(TIOCGWINSZ)`. snip reads the size through `stty` (ADR-0161), which says nothing of pixels. A preview command is
told nothing of pixels: fzf sets no environment variable for them.

## Decision

- `UnixTerminalDevice.ReadSize` keeps `stty` for the rows and columns and adds `ws_ypixel` from one `ioctl` on its own open
  `/dev/tty`. Windows, and a failed request, give 0.
- `ioctl` is variadic. On arm64 macOS a variadic argument is passed on the stack, which .NET cannot declare, so six arguments of
  nothing fill the registers left and the pointer follows them on the stack. Every other supported platform takes a plain call.
- `Snip.TerminalDevices.IntegrationTests` set and read the size of a pseudo-terminal, so that CI checks the call on Linux and macOS.
- `TerminalDeviceSize` and fzf's `TerminalSize` carry the height, so a change of it alone is a resize.
- The rows are computed in floating point: no pixel height or band count overflows, and a height of 0 means unknown.

## Measured

fzf 0.76.0 and `snip fuzzy` in a Linux container on 2026-12-27, in a tmux 3.4 pane of 40 columns by 10 rows that reports 320
pixels of height: images of 0, 5, 6, 12, 15 and 17 bands, text after an image on its line, two images on one line and an iTerm2
image. The captured screens were the same.
