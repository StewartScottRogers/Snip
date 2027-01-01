# ADR-0557: fd's and bat's programs start on Windows with CreateProcessW and an application name

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-999)

## Context

`ProcessStartInfo` has one text for the file and for `argv[0]`, so under ADR-0380 a program found where the bare name could find another
file saw its full path, and a bare name left the search to be done again at the start. fd 10.5.2 on Windows gives a program the name as it
came, quoted, and bat 0.27.0 gives its pager the path it found (both measured with a program that prints `GetCommandLineW`, started from a
quoted directory of `PATH`).

## Decision

- `Snip.ProgramStart.WindowsSpawn` calls `CreateProcessW` with an application name. It takes a path with a directory only, so the system
  searches for nothing, and asks `SideEffectGate` itself, after the port has asked.
- The command line is the name in quotes and then each argument, written as `ProcessStartInfo.ArgumentList` writes it
  (`WindowsSpawnTexts`). A batch file still runs through Windows' own `cmd.exe` with `RustBatchFileCommandLine`, under the name `cmd.exe`,
  as Rust does.
- The streams are given as `snip data` gives them (ADR-0453): no handle is inheritable in this process, and the program gets its three
  standard streams and no other. The pipes are `AnonymousPipeServerStream`s.
- Both ports hold what to start as a `PreparedStart` and get a `SpawnedProgram` back, which on Linux and macOS is still `Process.Start`.

## Consequences

- On Windows fd and bat give no program's start to .NET's `Process`, and nothing can take a program's place between the search and the start.
- This replaces what ADR-0380 says of the name a program sees, for fd and bat on Windows. fzf, gdu and Linux and macOS follow (BL-1000, BL-998).
- A program fd or bat starts no longer inherits other handles that snip's own parent left inheritable.
- `snip data`'s `WindowsCommandStart` keeps its own copy of the handle work, with its job (ADR-0513).
