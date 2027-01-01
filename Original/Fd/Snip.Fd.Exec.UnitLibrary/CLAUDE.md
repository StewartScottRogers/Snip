# Snip.Fd.Exec.UnitLibrary

--exec and --exec-batch: running a command for each result. Part of the fd port behind `snip find`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Side effects

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213).

## Which program runs

`FdProgramSearch` finds the program as fd's Rust does, and `FdProcessStart` makes the start of it (ADR-0380). On Windows that is a
`WindowsSpawnRequest` (ADR-0557) and off Windows a `UnixSpawnRequest` (ADR-0563), each with the file found and apart from it the name as it
came. A byte that is not UTF-8 reaches the program as it is. A batch file goes through `RustBatchFileCommandLine`, because `cmd.exe` would
run what stands after a `&` in a file's name.

## A command's streams

As under fd (ADR-0506): a command not written whole is given snip's terminal where there is one (no stream is passed to
`ProcessCommandLauncher` for it); a command written whole (parallel `-x`) has an empty standard input and pipes.
