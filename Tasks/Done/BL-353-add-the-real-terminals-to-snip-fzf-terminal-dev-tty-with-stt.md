---
id: BL-353
title: Add the real terminals to Snip.Fzf.Terminal: /dev/tty with stty on Unix, CONIN$ and the console mode on Windows
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-394, BL-349]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Platform, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Platform, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0169-fzf-s-real-terminal-waits-for-input-with-select-and-reads-windows-keys-as-console-records.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-353 — Add the real terminals to Snip.Fzf.Terminal: /dev/tty with stty on Unix, CONIN$ and the console mode on Windows

## Goal

`FzfTerminalFactory.Open()` returns an `IFzfTerminal` on the controlling terminal (not standard input or output) in raw mode with VT input, restoring the terminal on dispose, or reports that none can be opened.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). ADR-0161 fixes the approach. Unix: open `/dev/tty` for reading and writing, save the settings with `stty -g`, set raw no-echo mode with `stty` (arguments chosen to match what fzf's termios setup does, read from `src/tui/light_unix.go`), restore on dispose and on process exit, report size from `stty size` or `Console.WindowWidth/Height`, raise resize from `PosixSignalRegistration(SIGWINCH)`. Windows: `CreateFileW("CONIN$")` and `("CONOUT$")`, `SetConsoleMode` with `ENABLE_VIRTUAL_TERMINAL_INPUT`, without line and echo input, `ENABLE_VIRTUAL_TERMINAL_PROCESSING` on output, restore the old modes on dispose, resize by polling the console size on a timer. A failure to open (no controlling terminal, as under `setsid`) is a typed result, not an exception; the wiring task decides the message and exit code after measuring fzf. Read bytes feed `FzfInputDecoder` (BL-349) on a background task. Everything an OS call decides is in testable classes taking an `IStty`/`IConsoleModes` seam; the thin call sites are the excluded part.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Terminal.UnitTests/Platform` pin, with fake seams: the `stty` arguments for raw mode and for restore, the Windows mode flags set and restored, a failed open returning the typed failure, resize raising one event, and dispose restoring exactly once.
- [x] The only `[ExcludeFromCodeCoverage]` code is the OS call sites, each with a justification, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.
- [x] A manual note in the task log: opened on Windows and on a Linux terminal (WSL), typed a key, resized the window, quit, and the terminal was left usable.
- [x] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.IO.FileStream` over `/dev/tty` and `CONIN$`/`CONOUT$`, `System.Diagnostics.Process` to run `stty`, `System.Runtime.InteropServices` (`DllImport` of `kernel32` `GetConsoleMode`, `SetConsoleMode`, `CreateFileW`), `PosixSignalRegistration` for SIGWINCH, `Console.WindowWidth`/`WindowHeight`. This is platform code kept behind `IFzfTerminal`; mark only the classes that touch the OS with `[ExcludeFromCodeCoverage]` and a justification (as `EzaConsole`), and keep every decision (which stty arguments, which mode flags, how a failure is reported) in a testable class beside them.

Touches widened by the project CLAUDE.md, ADR-0169 and the ADR index (a shared list); no task in Doing touches them.

ADR-0169 records where this departs from the survey above: `select` and console records in place of blocking `FileStream` reads (which would take the first key typed to an `execute` command), and `stty size` in place of `Console.WindowWidth`. BL-430 holds fzf exit code 130 on signals.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 43bfbb4d 51edc681 501f264b 3f985e1c.
- 2026-12-21: Opened on real terminals with a throwaway program over `FzfTerminalFactory`. Windows 11, a pseudo-console with no visible window: typed keys (`a`, up, Escape, ctrl-c, ctrl-space, é, an emoji, Enter, both backspaces), clicked, resized 80x24 to 100x30 (one event), left and re-entered raw mode, quit; the console modes were 0x1f7 and 0x7 before and after, also after `Environment.Exit`; with no console the result was `FzfTerminalUnavailable`. Linux (WSL Ubuntu) under `script`, keys piped in and the resize made with `stty rows cols` and a sent SIGWINCH: the same keys, click and resize, a shell `read` run between raw modes got its line, quit; `stty -g` was the same before and after, also after exit, SIGTERM, SIGHUP and SIGINT; under `setsid` it was `FzfTerminalUnavailable`. Input was driven by scripts, not typed by a person. macOS was not run.
- 2026-12-21: Doing -> Done. FzfTerminalFactory.Open opens the controlling terminal in raw mode on Windows and Unix, or reports that there is none; 100% line and branch
