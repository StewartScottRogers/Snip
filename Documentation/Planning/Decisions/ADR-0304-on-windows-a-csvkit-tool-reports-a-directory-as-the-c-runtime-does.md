# ADR-0304 — On Windows a csvkit tool reports a directory as the C runtime does

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-508)

## Context

ADR-0091 gave a directory POSIX's answer, `IsADirectoryError: [Errno 21]`, on every platform. CPython never
gives it on Windows, where it opens files with the C runtime's `_wopen` (ADR-0184). Since ADR-0175 expands
wildcards there, `*` often names a directory, so the difference shows.

Measured on Windows 11, on two NTFS volumes, with `_wopen` in `ucrtbase.dll` and .NET's `File.OpenRead`:

| Path | `_wopen` | .NET |
|---|---|---|
| `dir`, `dir\.`, `.`, `..`, `C:` | 13 | `UnauthorizedAccessException` |
| `dir/`, `./` | 13 | `DirectoryNotFoundException` |
| `dir\`, `.\` | 2 | `DirectoryNotFoundException` |
| `/`, `C:/` | 13 | `UnauthorizedAccessException` |
| `\`, `C:\` | 2 | `UnauthorizedAccessException` |
| the root of a drive that does not exist, in any form | 2 | `UnauthorizedAccessException` |
| `missing/x.csv` | 2 | `DirectoryNotFoundException` |
| a file that access rights deny | 13 | `UnauthorizedAccessException` |
| a file's name ending in `/` or `\` | 22 | `IOException`, error 267 |

A last backslash changes the runtime's answer and a last slash does not: `CreateFileW` itself fails with error 3
for `dir\` and 5 for `dir/`.

## Decision

- On Windows `PythonOpenError.From` reports a directory as `PermissionError: [Errno 13] Permission denied`, or as
  `FileNotFoundError: [Errno 2] No such file or directory` when the path ends in a backslash, as measured.
- It reports the root of a drive that does not exist as `FileNotFoundError`, which .NET calls denied.
- Linux and macOS keep `IsADirectoryError: [Errno 21] Is a directory`.
- The platform is a parameter of an internal overload, so unit tests pin both answers on every platform.

This replaces ADR-0091's "POSIX's answer" for a directory on Windows. The rest of ADR-0184's mapping is unchanged.

## Consequences

`csvgrep -f`, `csvpy`, `csvsql --query` and in2csv's binary formats word these errors in copies of their own, and
still say `IsADirectoryError` on Windows until BL-509 and BL-510 make them call `PythonOpenError.From`.
