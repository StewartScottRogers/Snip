# ADR-0321 — snip data gives a prepipe command the file itself, and stops what outlives its reading

- **Status:** Superseded by ADR-0451 in when a command is stopped once `head` is done and in how long one that has closed its output may go on; the rest stands
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-702)

## Context

`--prepipe` and `--prepipex` read an input through a command. Measured with mlr 6.24.0, and read in `pkg/lib/file_readers.go` and
`pkg/lib/halfpipe.go` (BSD-2-Clause):

- For `--prepipe` the file is the command's standard input. .NET's `Process` can give a child only a pipe or this process's own
  standard input. The two differ: under `cmd.exe`, `set /p x= & more` prints the whole of a small file, since the file has a position to go back to.
- For `--prepipex` the name goes on the shell's command line, quoted; under `cmd.exe` a name it could act on is refused.
- A command that writes for ever ends with `head`: mlr stops reading after a batch and exits. The command then ends when it next
  writes, but not every command does: a `for /L` loop of `cmd.exe` was still running, and writing errors, after mlr had exited.
- With `COMSPEC=cmd.exe` mlr looks for `cmd.exe` in the current directory alone (`fork/exec cmd.exe: The system cannot find the file specified.`).

## Decision

- **The start** is written out for each platform with the open file as the command's standard input: `UnixCommandStart` calls
  `posix_spawn`, and gives `SIGPIPE` back its usual effect, which .NET turns off and a child inherits (`yes` then complains of a
  broken pipe, where under mlr it ends quietly). `WindowsCommandStart` calls `CreateProcessW` and passes on only the three standard streams.
  There the command line is built as Go's `syscall.EscapeArg` builds it (`GoCommandLine`), because that decides what `cmd.exe` sees.
- **Standard input** is the command's own when it is the process's. A reader that a caller of the .NET API gave is copied to a pipe.
- **Names** are quoted, and refused, exactly as in mlr.
- **`SideEffectGate`** is asked by `MillerPrepipe` for the main input and join's left file, and again by `MillerProcesses` before it opens
  the file.
- **Stopping.** Once the verbs ignore every further record, reading stops at the end of the batch, as in mlr. The pipe is closed, and a
  command that has not ended half a second later is stopped with everything it started. The same holds when the run fails. A command
  whose output did end is left to finish.
- **Shell.** A `COMSPEC` that is only a name starts nothing for `--prepipe`, `| command` and `tee -p`, with mlr's error, also when the
  current directory has such a file. `system` finds it in `PATH` and refuses one of the current directory, as Go's `LookPath` does.

## Consequences

- Three differences from mlr are kept: snip leaves no command running after `head`; it does not run a `cmd.exe` of the
  current directory; and with several inputs that each write for ever, `head` ends, where mlr reads the second without end.
- A file name that is not UTF-8 reaches a .NET program changed, so snip does not find the file. It is still one quoted word.
