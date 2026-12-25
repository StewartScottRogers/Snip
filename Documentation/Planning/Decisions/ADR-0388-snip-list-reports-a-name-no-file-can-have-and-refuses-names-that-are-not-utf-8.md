# ADR-0388 — snip list reports a name no file can have as eza does, and refuses names that are not UTF-8

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-887)

## Context

`snip find -0 | snip list` ended in an unhandled exception: the names reached .NET as one name that holds NUL, which .NET refuses with
an `ArgumentException`. So did an empty name and a name of only spaces. Measured with eza 0.23.5 on Windows and Linux (musl build), as
arguments and on standard input, with and without `--stdin`, under every option that opens a file or its folder:

| Name | eza on Windows | eza on Linux |
|---|---|---|
| holds NUL | `"a\0b": strings passed to WinAPI cannot contain NULs`, exit 2 | `"a\0b": file name contained an unexpected NUL byte`, exit 2 |
| empty (an argument) | error 3, exit 2 | error 2, exit 2 |
| only spaces | error 123, exit 2 | an ordinary name |
| `nul`, `\\.\nul`, `CONIN$`, `\\?\C:` | error 1, exit 2 | an ordinary name |
| `a.txt/`, a file | error 267, exit 2 | error 20, exit 2 |
| `src `, `src..`, `...`, a directory's path with spaces or dots after it | the directory cannot be listed: error 3, exit 0 | an ordinary name |
| ends in CR | an ordinary name with the CR in it | the same |
| bytes that are not UTF-8, on standard input | the program crashes; nothing is listed | the same, with another exit code |

The other names of the run are listed in every row but the last.

## Decision

- **A name is reported as eza reports it on the platform.** On Windows .NET asks for a file's facts in another way than eza, so when it
  fails Windows is asked again by opening the path as typed, and that error number is reported.
- **A directory's entries are read below its path as typed.** .NET drops the spaces and dots at the end first and lists the directory
  without them.
- **A NUL in an argument answers as one on standard input.** A command line cannot pass it, but the .NET API and the MCP server can.
- **Standard input that is not valid UTF-8 lists nothing, says so and ends with exit code 2.** eza's crash is not copied. Text that a
  program passes through the .NET API or the MCP server is already decoded and is not checked.
- **The CR of a CR LF line stays in the name,** as in eza (see also ADR-0382).

## Consequences

- The system words "name too long" itself: the pinned Linux eza carries musl's text, and Snip prints glibc's on a glibc system.
- On Linux and macOS an argument that is not UTF-8 is still reported as missing, because .NET cannot pass its bytes on. That is filed
  as a task. ADR-0423 changed this.
