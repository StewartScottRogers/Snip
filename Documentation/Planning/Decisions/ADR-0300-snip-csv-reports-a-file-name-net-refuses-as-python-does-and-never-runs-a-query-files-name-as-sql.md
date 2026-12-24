# ADR-0300 — snip csv reports a file name .NET refuses as Python does, and never runs a query file's name as SQL

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-509)

## Context

`csvgrep -f`, `csvpy` and `csvsql --query` worded Python's `OSError` themselves and knew three causes, so any other
.NET exception ended `snip`, and `csvsql --query` ran the name of a locked query file as SQL. `PythonOpenError.From`
(ADR-0184, ADR-0304) maps the exceptions .NET throws for a file. Two questions were left.

1. .NET throws `ArgumentException`, which is no file error, for an empty name, a name holding NUL and, on Windows, a
   blank name. Measured on Windows 11, `_wopen` in `ucrtbase.dll` gives errno 2 for an empty and a blank name. CPython
   never passes on a NUL: `open` raises `ValueError: embedded null character` on Windows and `embedded null byte`
   elsewhere (ADR-0305, measured on Linux; this record first gave the Windows text for every platform).
2. `csvsql.py` line 248 decides with `os.path.exists(query)` whether a `--query` is a file; the exception .NET throws
   does not say that. Measured, an existing directory with a last slash gives the same `DirectoryNotFoundException`
   as the SQL `select 1/2`.

## Decision

- An empty or blank name is `FileNotFoundError: [Errno 2] No such file or directory`.
- A name holding NUL is that `ValueError` for every tool's input file. In `csvgrep -f` argparse catches that error, so
  the message is `argument -f/--file: invalid FileType('r') value: 'a\x00b'`, with exit code 2.
- When a `--query` cannot be opened, `Path.Exists` decides: a name that exists is Python's error, one that does not is
  SQL. `FileNotFoundException` always means SQL, because `Path.Exists` finds a link to a missing file and
  `os.path.exists` does not.

## Consequences

- A query file in a directory that may not be searched is SQL off Windows, as in csvkit: `os.path.exists` is false there.
- `PythonOpenError.From` makes both translations, so every tool's input file has them (BL-749), in2csv's schema and binary
  formats included. With csvkit itself only the NUL text off Windows was measured, for a file in2csv writes.
