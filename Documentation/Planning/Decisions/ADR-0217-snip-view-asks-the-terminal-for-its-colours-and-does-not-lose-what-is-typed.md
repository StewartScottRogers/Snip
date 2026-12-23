# ADR-0217 — snip view asks the terminal for its colours as bat does, and does not lose what is typed meanwhile

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-295)

## Context

Under `--theme=auto` bat 0.27.0 asks the terminal for its text and background colours (OSC 10 and OSC 11) through the
terminal-colorsaurus crate 1.0.3 (MIT, Bat.md), then picks the dark or light theme. ADR-0044 left that for later. The crate
reads until the answer comes or a second passes, and drops everything else it read: measured, text typed before or during the
question is gone afterwards.

## Decision

- **The question, the terminals not asked, the time limit and the comparison of the two colours are the crate's.** The pure
  part is in `Snip.Bat.Themes.Selection`; `Snip.Bat.ColourSchemes` asks, over `Snip.TerminalDevices` behind `IBatTerminal`.
- **Typed input is kept, which differs from bat on purpose.** What is typed before the answer does not spoil the answer.
  - On Windows it is read, then written back to the console's input. Cursor and function keys are not written back, and
    Ctrl+C interrupts.
  - On Linux and macOS it is not read until the terminal shows that it answers: snip counts the unread bytes every 10 ms,
    and at least 5 arriving together (the shortest answer) are an answer. At a terminal that never answers, keys
    therefore stay unread for the next program. Once a terminal answers, what was typed before is written back with `TIOCSTI`.
- **The terminal is asked only when the theme can change the output, and once a run.** bat asks even when it prints plain
  text, and twice for `--list-themes`. The output is the same.

## Consequences

A terminal that never answers costs one second, not two. Still lost: on a Linux kernel that refuses `TIOCSTI`
(`dev.tty.legacy_tiocsti=0`), what is typed in the moment before a terminal answers; and there, a paste or a key of 5
or more bytes at a terminal that never answers. During the wait on Linux and macOS, Ctrl+C is left unread like any key, so it
does not interrupt. With `--theme=auto:always` the .NET API and the MCP server ask the terminal of their own process, if it has one.
Measured on Windows 11 and Linux; macOS was not.
