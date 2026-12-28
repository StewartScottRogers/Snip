# ADR-0567: fzf's and gdu's programs start on Windows with Go's command line

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-1000)

## Context

fzf 0.76.0 and gdu 6.0.0 on Windows give a program its name as given and each argument as Go's `syscall.EscapeArg` writes it, and fzf
gives `cmd` its `/s/c "command"` line with no name at all (measured with a program that prints `GetCommandLineW`, started from a quoted
directory of `PATH`). A batch file is run by `cmd.exe /c` followed by that line, so `cmd.exe` looks for the name again. `.NET`'s `Process`
quotes more than Go does: a batch file given `a"&b` by it runs `b`, which it does not under fzf.

## Decision

- Both ports start every program on Windows with `Snip.ProgramStart.WindowsSpawn` (ADR-0557) and the file `GoProgramSearch` found.
- The command line is `GoWindowsCommandLine`'s, or for `cmd` under fzf the raw line alone.
- A batch file is started the same way, under its name as given, as the upstreams start it. `cmd.exe` then searches for the name again;
  `GoProgramSearch` has already refused a name the current directory would hide.
- `WindowsSpawn` also takes a new process group (fzf, ADR-0514) and handles for streams that are not pipes (gdu's `NUL`), and refuses a
  NUL in a variable as it does in the command line. Both ports report that refusal as Go's `invalid argument`.

## Consequences

- A program sees the same command line as under the upstream, and an argument does under `cmd.exe` what it does there.
- What gdu starts to open an item gets `NUL` as its streams, as under gdu, not pipes snip reads.
- Under a batch file, a file that appears between snip's search and `cmd.exe`'s own can be the one that runs, as under the upstream.
- This replaces what ADR-0380 says of the name a program sees, for fzf and gdu. `snip search` alone still starts programs on Windows
  through `Process` with `ProgramStartName`.
