# Snip.TerminalDevices.UnitLibrary

The process's controlling terminal as a device of bytes: raw mode, size, reading with a timeout, writing. Shared by the
ports that use the terminal itself (`snip fuzzy`'s finder, `snip disk`'s terminal UI and `snip view`'s colour-scheme question), which may not reference each other (ADR-0004,
ADR-0196).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References only the BCL, `Snip.SideEffects`, which can refuse the terminal (ADR-0213), `Snip.ProgramStart`, which finds `stty` and `tput` (ADR-0380), and `Snip.StandardStreams`, which sets a Windows console's mode (ADR-0450). What a program makes of the bytes - keys, frames, colours - stays in that program's port.
- `SystemTerminalDevice.Open` gives the real `ITerminalDevice`: `/dev/tty` on Unix (`UnixTerminalDevice` over `IStty` and
  `ITtyStream`), `CONIN$` and `CONOUT$` on Windows (`WindowsTerminalDevice` over `IWindowsConsole`), so it works
  whatever the standard streams are. Input is VT bytes on both; Ctrl+C arrives as byte 3 (ADR-0169).
- `SystemTerminalDevice.Open(device)` is fzf's `--tty-default`: `UnixTtyChoice` picks the device, and a name that is no terminal is never
  written to (ADR-0601). Windows ignores it.
- `ProcessExitWatch` calls back before the process ends, so a program can restore the terminal. A program that ends by itself on a
  signal gives it `takesSignal` (ADR-0524); what a signal does is `ProcessExitSignal`'s.
- `ITerminalDevice.ReadSize` gives a height in pixels on Linux and macOS, by `TIOCGWINSZ` (`WindowSizeRequest`, ADR-0543), since `stty` says none; 0 elsewhere.
- `TerminalCellWidth`: 2 columns for East Asian wide characters and emoji, 1 for the rest.
- Only the operating system call sites are excluded from coverage; the devices are tested with fakes.
- These ports build against this: change an existing member only as its own task.

## Licence

`SttyArguments`, `ConsoleInputModes`, `ConsoleOutputModes` and `DefaultTerminalSize` follow `src/tui` of fzf 0.76.0, which
is MIT, `Copyright (c) 2013-2026 Junegunn Choi` (ADR-0003; `Documentation/Product/Upstreams/Fzf.md`).
