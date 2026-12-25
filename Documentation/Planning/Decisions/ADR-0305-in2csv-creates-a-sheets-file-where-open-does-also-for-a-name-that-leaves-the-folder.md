# ADR-0305 — in2csv creates a sheet's file where Python's open does, also for a name that leaves the folder

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-510)

## Context

`in2csv --write-sheets - --use-sheet-names` puts each sheet's name in a file name, `<base>_<name>.csv`, and csvkit checks
nothing. Excel refuses `/ \ ? * [ ] :` in a name, but a file made by hand can hold them, so whoever made the workbook has a
say in where its files go. A failure to create one ended `snip` with an unhandled .NET exception.

Measured with csvkit 2.2.0 on Python 3.14.11 on Linux, on a workbook whose second of three sheets has the name given:

| Second sheet's name or file | in2csv | snip before |
|---|---|---|
| `x/../../escaped`, no directory `book_x` | `FileNotFoundError` | **wrote `../escaped.csv`** |
| the same, `book_x` a directory | writes `../escaped.csv` | the same |
| the same, `book_x` a link to a directory elsewhere | writes beside that directory's parent | wrote `../escaped.csv` |
| `a/b`, over 255 bytes, a directory in its place, read-only | the `OSError` subclass | unhandled exception |
| a NUL in it | `ValueError: embedded null byte` | unhandled exception |
| control characters, `CON`, `a:b`, `a\b`, `a?b`, empty | writes the file | the same |
| the file locked by another process with `flock` | writes the file | unhandled exception |

After a failure the first sheet's file stays and the third is not written.

On Windows CPython opens with `_wopen` (ADR-0184). Compared there with .NET over 24 names, `_wopen` also takes `x/..` out of
the text, so `x/../../escaped` leaves the folder. `book_a:b.csv` writes the stream `b.csv` of a file `book_a`; `book_CON.csv` is
a plain file. `_wopen` shares the file with other readers and writers, which `File.Create` does not.

## Decision

- **snip writes where in2csv writes, and refuses nothing more**: a name may leave the folder wherever csvkit lets it, as ADR-0002
  asks. Through the MCP server no sheet is written at all (ADR-0213).
- **Off Windows a path's `..` is followed on the disk**, by `SystemPathFollowing`, since .NET takes `x/..` out of the text before the
  system sees it. A directory in front of a `..` must exist, and links are followed.
- **A failure is worded by `PythonOpenError`**, for the path as in2csv has it. A refusal by `SideEffectGate`, also an
  `IOException`, passes through unchanged, and the gate is asked before the disk is looked at.
- A NUL in the name is `ValueError`: `embedded null character` on Windows, read from `Modules/_io/fileio.c` and
  `Objects/unicodeobject.c` at v3.14.11, and `embedded null byte` elsewhere.
- The file is opened with `FileShare.ReadWrite`, as `_wopen` shares it; off Windows .NET then takes no lock.

## Consequences

- A person who converts a workbook they do not trust should leave `--use-sheet-names` out: the files are then numbered.
- A sheet's path through a file is `FileNotFoundError` where CPython says `NotADirectoryError`, as ADR-0184 records.
- Off Windows a directory in front of `..` that may not be searched is passed, where the system refuses with `EACCES`.
- The input file itself is opened by the system, which follows `..` (ADR-0308, amended by BL-752).
