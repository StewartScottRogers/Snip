# Snip.ProgramStart.UnitLibrary

Decides which file a program given by name is, so that a file somebody put in the current directory never runs where the upstream
would not run it (ADR-0380). `UnixSpawn` is the one place that calls `posix_spawn` (ADR-0544). `ChildExitSignal` lets an executable of Snip's
own see its programs end when it was started with `SIGCHLD` ignored (ADR-0417), and says why a
program must not be started in a caller's process that ignores it (ADR-0480). Shared by the ports that start programs, which may not
reference each other (ADR-0004).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References only the BCL, `Snip.SideEffects` and `Snip.UnixPaths`. A caller asks `SideEffectGate` before it starts a program; `UnixSpawn`
  asks it again, so that no start through it can be left ungated.
- Never declare `posix_spawn` in a port: give `UnixSpawn` the file, and apart from it the arguments from the program's name on. It does not wait.
- `ChildExitSignal.StopIgnoring` is the first line of `Main` in `Snip.Console` and `Snip.Mcp`, and is called nowhere else: in the .NET API the process is the caller's.
- Every start whose end is waited for asks `ChildExitSignal.FindWaitRefusal` first: in a process that ignores `SIGCHLD` .NET's wait never
  returns and `waitpid` gives no exit code (ADR-0480).
- Never give `Process.Start` a bare name that was not first through `ProgramStartName.For`: `CreateProcess` and .NET look in snip's own
  directory and the current directory before `PATH`.
- `WindowsSpawn` takes the file and the command line apart, so the program sees the name the upstream gives it (ADR-0557). It takes a path
  with a directory only and asks the gate again. `OutputPipeBytes` sizes the output pipe: rg's is 64 KiB (ADR-0340). A port holds what
  to start as a `PreparedStart` and gets a `SpawnedProgram` back.
- `GoWindowsCommandLine` is Go's command line (fzf, gdu). `cmd.exe` reads it otherwise than `WindowsSpawnTexts`' (fd, bat), so a
  port writes what its upstream writes (ADR-0567).
- Off Windows a `PreparedStart` is a `UnixSpawnRequest`, and `SpawnedProgram` makes the pipes and waits. Never start a program there with
  `Process`, which cannot keep its name apart from its file (ADR-0563).
- `SearchPath` splits `PATH`; `ProgramFileSystem` is the seam: which system, its variables, its directories and what a path is. Every rule is tested for both systems everywhere.
- `GoProgramSearch` is Go's `exec.LookPath` (fzf, gdu). fd's search is Rust's and lives in `Snip.Fd.Exec`; bat's is grep-cli's and lives in
  `Snip.Bat`. A program snip itself needs (`stty`, `tput`) comes from `ProgramFileSystem.FindInFullPathDirectories`.
- `WindowsCommandLine` reads the command line of the process with its quotes, for the ports that expand wildcards (mlr, bat; ADR-0399, ADR-0433). Only the snip
  executable's arguments come from it: ask first whether the run writes to the process's own output.
- `RustBatchFileCommandLine` is how Rust's standard library starts a `.bat` or `.cmd` file (fd, bat). Go escapes nothing for `cmd.exe`.

## Licence

`GoWindowsCommandLine` follows Go's `syscall.EscapeArg` and `GoProgramSearch` its `os/exec` (BSD-3-Clause, Copyright (c) 2009 The Go Authors) and `RustBatchFileCommandLine` Rust's
`library/std` (MIT or Apache-2.0, The Rust Project Developers), both checked against the pinned upstream binaries.
