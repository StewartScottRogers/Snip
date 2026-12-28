# ADR-0569: rg's and mlr's programs start on Windows with the path apart from the command line

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-1003)

## Context

BL-755 moved `snip search`'s start on Windows to `WindowsSpawn`; `snip data`'s `system` and `exec` still used .NET's `Process`, `exec` by
a bare name. Measured with a program that prints `GetCommandLineW`, started from a quoted directory of `PATH`:

- rg 16.0.0 gives `--pre`, a `-z` program and `--hostname-bin` the program as it resolved it (no `.exe` added) as its name, and a batch file
  `cmd.exe /e:ON /v:OFF /d /c "..."` under the name `cmd.exe`.
- rg and fd 10.5.2 put an argument in quotes only when it is empty or has a space or a tab. `WindowsSpawnTexts` also quoted other white
  space, such as a no-break space in a file name, and a quote.
- rg starts nothing for a `--pre` in a configuration file that holds a NUL or a quote, and says why; for a quote the system's error,
  which depends on what of the path there is. snip had no words for the NUL, and one error for every quote.
- mlr 6.24.0 gives `system` and `exec` the name as given and Go's command line.

## Decision

- `snip search` refuses a program's text with a NUL or with no directory before anything starts; one with a quote is given to the system
  without a command line, and the system refuses it, as it does for rg.
- `WindowsSpawnTexts` quotes as Rust does, for rg, fd and bat.
- `snip data` starts `system` and `exec` through its own `WindowsCommandStart` (ADR-0453), with `GoCommandLine`. A NUL in a word starts
  nothing. A path without its extension gets one from `PATHEXT` in the search, since the start adds none.
- `ProgramStartName` is removed: no port gives `Process.Start` a name without a directory.

## Consequences

- A program sees the same command line as under rg and mlr, and a batch file runs of an argument what it runs under them.
- `system` and `exec` are in their job before they run, which replaces the third decision of ADR-0513.
- This replaces what ADR-0398 and ADR-0380 say of the name a program sees, what ADR-0557 says of how arguments are written, and the last
  consequence of ADR-0567. ADR-0380's choice between a name and a path for .NET is gone.
