# ADR-0169 — fzf's real terminal waits for input with select and reads Windows keys as console records

- **Status:** Accepted
- **Date:** 2026-12-21
- **Decided by:** Claude under Stewart's delegation (BL-353)

## Context

ADR-0161 has the finder read `/dev/tty` and `CONIN$`, set raw mode with `stty` or `SetConsoleMode`, and use no
P/Invoke on Unix because termios structs differ. A blocking read on either cannot be cancelled in .NET, so a reader
waiting for a key when the finder runs a command (`execute`) would take the first key typed to that command. On
Windows `ReadFile` and `WriteFile` also convert through the console's code pages.

## Decision

- **No standing reader.** The terminal is read only while `ReadEventAsync` waits, in waits of at most 50 ms, on the
  thread pool. A cancelled read loses no key.
- **Unix waits with `select`** (one P/Invoke of `libc`), as fzf does. Its descriptor set and `timeval` read the same on
  64-bit little-endian Linux and macOS; `poll` does not work on `/dev/tty` on macOS. Modes still go through `stty`, run
  by `/bin/sh` with `/dev/tty` as standard input, with the flags of Go's `term.MakeRaw` spelled out, because `raw`
  differs by platform. The size is `stty size`, since `Console.WindowWidth` asks standard output, which is often a pipe.
- **Windows reads `ReadConsoleInputW` and writes `WriteConsoleW`**, UTF-16 both ways, so code pages do not matter.
- **Ctrl-c is a key on both platforms.** fzf's light renderer keeps `ENABLE_PROCESSED_INPUT` on Windows and quits on the
  signal; here the flag is off and the keymap decides. The other flags are fzf's.
- **The mode is restored on SIGTERM, SIGHUP, SIGQUIT and SIGINT as well as at process exit**, because .NET 10 does not
  raise `ProcessExit` for them. The signal then ends the process as usual. An interrupt while raw mode is left for a
  command is ignored, as fzf ignores it.
- **An `EnterRawMode` scope's end restores the mode from before opening**, though opening already entered raw mode, so
  the finder can hand the terminal to a command and enter raw mode again.

## Consequences

Measured on 2026-12-21 on Windows 11 (a pseudo-console) and Linux (WSL Ubuntu, under `script`): keys, mouse, resize,
handing over to a command, and the mode restored on dispose and exit; on Linux also on the signals. macOS was not run.
A signal restores the mode only: leaving the alternate screen and fzf's exit code 130 are the finder's to add.
