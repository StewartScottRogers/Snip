# ADR-0433 — snip view expands wildcards on Windows as bat does, but never into an option

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-956)

## Context

`cmd.exe` and PowerShell pass `*.txt` on as it is. bat.exe 0.27.0 expands it itself: it takes every argument from the crate `wild` 2.2.1, which
finds files with `glob` 0.3.3. `snip view *.txt` failed. ADR-0399 did the same for `snip data`, with mlr's other rules.

A name bat finds becomes an argument like any other. Measured: in a folder with files named `-n` and `--style=grid`, `bat *` takes both for
options and prints the rest with line numbers. A file named `--pager=x` in a folder somebody else made would choose the program bat starts.

## Decision

1. **The search is bat's**, translated from both crates (MIT, recorded in `Bat.md` before their source was read): `Snip.Bat.Wildcards`. Every
   argument is expanded, those of options and of `cache` too, and a pattern that matches nothing or is not valid stays as it is.
2. **Only for the snip executable**, as in ADR-0399: a run whose standard output is the process's own. In the .NET API and the MCP server a wildcard is
   a name like any other. `MSYSTEM` plays no part, as in bat: Git Bash has expanded what it could, and a quoted wildcard reaches both programs the same.
3. **Quotes come from the raw command line**, which is split as `wild` does it. `WindowsCommandLine`, which reads it, moved from the Miller port to
   `Shared/ProgramStart`, since two ports need it.
4. **A match is always a file.** One that starts with `-` gets `.\` in front unless `--` stands before it. So does one named `-`, which means
   standard input. This differs from bat on purpose. A match named `cache` keeps its name: the file is there, so there is no `cache` subcommand, as in bat (BL-848).
5. **Devices are not searched.** A pattern below `\\.\` stays as it is, because opening what it finds, such as a pipe of another program, can do something.

## Consequences

- The header and the errors name such a file `.\-n`, where bat never shows it. Typing `-n` or `--pager=x` works as before.
- `**` follows links as bat does, so a junction that leads back is walked until Windows refuses the path.
- For a share alone with a wildcard, such as `\\server\sh?re`, bat panics with exit code 101; snip reports a file it cannot open, exit 1.
- When the process has no standard output at all, nothing is expanded, as in ADR-0399.
