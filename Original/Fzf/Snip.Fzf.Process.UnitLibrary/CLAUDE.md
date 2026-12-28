# Snip.Fzf.Process.UnitLibrary

The child processes of fzf's interactive finder: the `IFzfProcessRunner` seam, the shell fzf runs
commands through, how it quotes inserted text, and the `FZF_*` variables it exports. Part of the fzf
port behind `snip fuzzy` (ADR-0161).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence

Translated from fzf 0.76.0 (MIT, Copyright (c) 2013-2026 Junegunn Choi): `src/util/util_unix.go`,
`src/util/util_windows.go` and `environImpl` in `src/terminal.go`.

## Layout

- `Running/` - the seam and its rules (BL-357). Placeholder expansion goes in `Templates/` (BL-358).
- `FzfShell.Choose(platform, $SHELL, --with-shell)` picks the shell; the platform is injected, so every
  platform's rule is tested everywhere. Unix: `--with-shell` split by Snip.Fzf.Options' `FzfShellWordsParser`,
  comments off (ADR-0206; stops at an unquoted `;&|<>`, falls back on a parse error), else `$SHELL -c`, else `sh -c`; `fish` and `nu` quote
  their own way. Windows: `--with-shell` split on whitespace only (no quotes), else `$SHELL`, else `cmd`;
  `cmd*` gets `/s/c "command"` as a raw command line, `pwsh*` and `powershell*` get `-NoProfile -Command`
  (case-sensitive prefixes: `PWSH` is unrecognised and gets `-c`), `nu` and `nu.exe` get `-c`.
- `FzfShell.CommandLineFor(command, ownProcessGroup)`: `ownProcessGroup` is fzf's `setpgid` (true for
  preview, `reload`, `FZF_DEFAULT_COMMAND` and background transforms). `pwsh` then also gets
  `-NonInteractive` first.
- `FzfChildEnvironment.For(state, forPreview, info)` returns the variables in fzf's order; a preview also
  gets `LINES` and `COLUMNS`. `FZF_PORT` and `FZF_SOCK` are never set (no `--listen`, ADR-0161).
- `FzfInputMode.Terminal` and `FzfOutputMode.InheritOrTerminal` give a child the terminal when the finder's own stream is
  redirected (ADR-0177, `TerminalStreams`). `FzfProgramSearch` finds the program and says why it cannot start, in Go's words;
  one from the current directory is refused (ADR-0380).
- On Windows a request with `NewProcessGroup` starts with `CREATE_NEW_PROCESS_GROUP` and is cancelled with `CTRL_BREAK` to the group;
  every other child, and one whose event fails, is killed alone (`ProcessTreeChild`, ADR-0514). Send the event only while the child's handle
  is open: for an ID no process has, Windows delivers it to every process of the console.
- On Linux and macOS a request with `NewProcessGroup` is started by `UnixSpawn` (`Snip.ProgramStart`, `posix_spawn`) and leads its own group;
  cancelling kills the group while the child is unreaped, and never after (`UnixProcessGroup`, ADR-0302). A request without it is a
  `SpawnedTreeChild`, which kills the process tree. Every child there sees its program's name as given, and one that `ReplacesFinder`
  (`become`) the path found; a terminal stream is `/dev/tty` opened here (ADR-0563).
- `StandardOutputReader` may return or fail before the command ends: what the command prints after that is dropped, and only cancelling
  ends the command.
- A call cancelled before it returns always throws `OperationCanceledException`, in every output mode and also when the command had
  already ended or its reader failed (BL-961). `SystemProcessRunner.CollectOrKillAsync` takes a fake `FzfStartedChild` in the unit tests.
- `ScriptedProcessRunner` is public so other fzf parts' tests can use it. `SystemProcessRunner`, `TerminalStreams`,
  `ProcessGroupChild`, `SpawnedTreeChild`, `ProcessTreeChild` and `LibcProcessCalls` are excluded from coverage;
  `Snip.Fzf.Process.IntegrationTests` runs all but `TerminalStreams` on Linux and macOS, and streamed output and cancellation on Windows.

## Known differences from fzf (BCL limits)

- On Windows the child's raw command line starts with the resolved program path, quoted, where Go
  passes the name as given (fzf's `cmd` line has no program name at all). Only a child that reads its
  own raw command line (`%CMDCMDLINE%`) can tell.
- A Windows shell given as a bare UNC share (`\\server\share`) takes its kind from its last element,
  where Go's `filepath.Base` returns `\`.

## Side effects

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213).
