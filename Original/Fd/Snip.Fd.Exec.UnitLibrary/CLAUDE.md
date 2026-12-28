# Snip.Fd.Exec.UnitLibrary

--exec and --exec-batch: running a command for each result. Part of the fd port behind `snip find`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Side effects

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213).

## Names that are not UTF-8

`Process.Start`, used off Windows, writes U+FFFD, the name of another file, for a byte that is not UTF-8. Such a command line goes through
`ByteKeepingCommandLine` of `Snip.ProgramStart` (ADR-0469). Never hand `Process.Start` a text that `PathBytes` holds bytes in.

## Which program runs

`FdProgramSearch` finds the program as fd's Rust does, and `FdProcessStart` makes the start of it (ADR-0380). On Windows that is a
`WindowsSpawnRequest`, with the file found and apart from it the name as it came (ADR-0557). Off Windows it is a `ProcessStartInfo`: never
give it a name as it came, which would run a file of the current directory first. A batch file goes through
`RustBatchFileCommandLine`, because `cmd.exe` would run what stands after a `&` in a file's name.

## A command's streams

As under fd (ADR-0506): a command not written whole is given snip's terminal where there is one (no stream is passed to
`ProcessCommandLauncher` for it); a command written whole (parallel `-x`) has an empty standard input and pipes.
