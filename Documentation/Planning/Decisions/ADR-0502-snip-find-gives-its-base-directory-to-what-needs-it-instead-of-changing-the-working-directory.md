# ADR-0502: snip find gives its base directory to what needs it instead of changing the working directory

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-932)

## Context

fd makes `-C`/`--base-directory` its process's working directory, so every relative path and every `-x` command starts there. `snip find`
also runs inside a program that used the .NET API, and inside the MCP server, whose working directory is not Snip's to change.

## Decision

- `FdBaseDirectory` works out the full path fd would have: on Linux and macOS the real path, on Windows the path as Windows reads it. It
  takes the working directory's place for the search paths, the ignore files, `-p` and `-a`.
- `-x` and `-X` commands get it as `ProcessStartInfo.WorkingDirectory`. .NET and Windows look for a relative program from the parent's
  working directory, so `FdProcessStart` finds the program from the base directory and starts it by its full path.
- Where the base directory's path is not UTF-8, `-x` and `-X` are refused: .NET would write U+FFFD and start them in another folder.
  Searching and printing there work, by the bytes (ADR-0454). ADR-0491's refusals are unchanged.
- A search path such as `Z:sub` starts from the base directory when that is on drive Z. `DirectoryWalker` now tells
  `IgnoreDirectory.OpenRoot` the full path of such a root, which it took from the process's own current folder on that drive.

Running the commands through a shell that changes directory first was rejected: it changes the program's own name and errors for every
command, to serve a folder name that is not UTF-8.

## Consequences

- A script started as `./tool` under `-C` sees its full path as `$0`.
- On Windows a base directory given behind `\\?\` loses that prefix, so fd's own `-x` of a batch file there fails and Snip's does not.
- macOS is not measured; it follows Linux, as Rust does.
