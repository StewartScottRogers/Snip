# ADR-0505: snip find takes the ls of -l only from a directory PATH gives in full

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-933)

## Context

fd runs `ls` for `-l`/`--list-details`. On Linux and macOS it starts it by name, so an empty or relative directory in `PATH` (`.`, a
trailing `:`) finds it in the current directory, which may be a folder somebody else filled and only asked to have listed. With `-C` the
command starts in the searched folder, so such an entry finds an `ls` planted there. Unlike `-x` and `-X`, `-l` names no program: the
user asked for a listing, not for a command of theirs to be run.

## Decision

- `FdListCommand` looks for `ls` (and on macOS `gls`) as `-x` does (ADR-0380), but takes only a file in a directory given in full:
  `PATH`'s full entries and, on Windows, the directories Windows searches itself. Where every entry of `PATH` is full it is started by
  the name `ls`, so its messages read as under fd; otherwise by the full path found.
- Where none is found, nothing is started: Windows says that `-l` needs GNU `ls`, as fd does, and elsewhere it is `Command not found`.
- fd's probes `ls --version` and `gls --version` are not run: the file being there answers, and a search starts no program it need not.
- `-x` and `-X` are unchanged: they run the program the user names, as fd does.
- The command starts through `ProcessCommandLauncher`, which asks `SideEffectGate` (ADR-0213), so the MCP server cannot run it.

## Consequences

- With an `ls` reachable only through a relative entry of `PATH`, fd lists with it and `snip find -l` does not.
- A program that is there but cannot be started is reported when it is run, where fd's probe on Windows calls it not installed.
