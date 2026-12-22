# ADR-0183 — snip opens its standard streams itself off Windows, in the shared Snip.StandardStreams

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-498)

## Context

Every `snip` command on Linux and macOS sent the terminal `ESC[?1h ESC=`, which no upstream writes and which changes what the
cursor keys send afterwards. ADR-0180 says how .NET comes to do it and took fzf's finder out of its way with
`FzfStandardStreams`, but `Snip.Console` still used `System.Console`, and may not reference a port (ADR-0004). Asking for
`Console.In`, `Out` or `Error` is enough to cause it, and so is `Console.WindowWidth`; several ports ask for the first three only
to compare them with the stream they were given.

## Decision

- **One shared library, not a second copy.** The descriptor stream moved from `Snip.Fzf.Terminal` to `Shared/StandardStreams`
  (`Snip.StandardStreams.UnitLibrary`), and learned to read. The console host, the fzf port and the eza port use it.
  `FzfStandardStreams` stays as fzf's name for it, so the finder's callers do not change.
- **Off Windows `Program.Main` replaces the console's reader and writers** (`Console.SetIn`, `SetOut`, `SetError`) before
  anything asks for them. .NET then never makes its own, so a port that compares its stream with `Console.Out` neither changes nor
  sets the terminal up. This ends ADR-0141's "`Console.SetOut` is not called" off Windows. What a command is given is as
  before: the console's own reader and writer for a terminal, a `StreamReader` or `StreamWriter` for a file or pipe.
- **Text to and from a terminal off Windows is UTF-8**, whatever the locale's character set, as the upstreams write it.
- **Terminal input is read from the descriptor.** The terminal itself edits and hands over a line at a time, as for the
  upstreams, in place of .NET's own line editor.
- **`ProcessTerminalWidth`** asks the terminal of standard output for its width through the runtime's own wrapper of `ioctl`.
- **On Windows nothing changes:** `Console` writes no such bytes there.

## Consequences

A command must not call a member of `Console` that sets the terminal up: `WindowWidth`, `ReadKey`, `CursorLeft`
and the like. `IsInputRedirected`, `IsOutputRedirected` and `IsErrorRedirected` are safe. `Snip.Mcp` still uses `Console`: its
standard streams are a client's pipes. macOS was not run.
