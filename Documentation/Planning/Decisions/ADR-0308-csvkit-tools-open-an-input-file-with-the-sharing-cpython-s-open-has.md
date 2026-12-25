# ADR-0308 — csvkit tools open an input file with the sharing CPython's open has

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-511)

## Context

The csvkit tools opened files with `File.OpenRead`, which refuses a file another process has open for writing on
Windows, and takes an advisory lock on Linux. CPython's `open` does neither.

Measured on Windows 11 with `_wopen` in `ucrtbase.dll`, which CPython calls, and .NET's `FileStream` for reading:

| The file's holder | `_wopen` | `FileShare.Read` | `FileShare.ReadWrite` | `ReadWrite \| Delete` |
|---|---|---|---|---|
| writes, shares reading, with or without writing | opens | error 32 | opens | opens |
| shares nothing, or only writing | error 32 | error 32 | error 32 | error 32 |
| deletes the file when it closes it | error 32 | error 32 | error 32 | opens |

While `_wopen` or `FileShare.ReadWrite` has the file open, a writer that shares reading can open it, and the file cannot be
deleted or renamed. With `ReadWrite | Delete` it can.

Measured on Linux (.NET SDK 10.0.405 container): .NET fails with errno 11 for every `FileShare` value when a .NET
process holds the file with `FileShare.None`, and while .NET reads a file with any of them, a .NET writer that asks for
`FileShare.None` is refused. The C library's `open` opens the file, and does not stop the writer. Only the process-wide
switch `System.IO.DisableFileLocking` turns .NET's lock off.

## Decision

- `PythonFileOpening.OpenForReading`, in `Snip.Csvkit.Arguments`' `Input/`, opens every input file of a real run:
  `CsvkitToolEnvironment.FromProcess` and `CsvkitProcessEnvironment` both use it.
- On Windows it shares reading and writing but not deletion.
- On Linux and macOS it opens through the .NET runtime's own `open` wrapper (ADR-0014), so no lock is taken or looked at.
  The process-wide switch is not used, because it would change the other commands and a program that uses `Snip.Api`.
- There .NET is not asked about the path at all, not even whether it is a directory or why it cannot be opened: .NET shortens
  `x/../in.csv` to `in.csv` first (amended below).
- SQLite database files keep their own sharing.

## Amendment of 2026-12-24 (BL-752): a path holding `..`

At first only a missing file was reported from the system's own answer, and every other failure was left to .NET's open. Measured
with csvkit 2.2.0 on Linux, as an ordinary user, that read another file without a message:

| The path given | csvkit | snip before |
|---|---|---|
| `link/../in.csv`, `link` to a directory elsewhere | the file beside that directory | the same |
| `missing/../in.csv` | `FileNotFoundError` | the same |
| `in.csv/../in.csv` | `NotADirectoryError: [Errno 20] Not a directory` | **read `in.csv`** |
| `loop/../in.csv`, `loop` a link to itself | `OSError: [Errno 40] Too many levels of symbolic links` | **read `in.csv`** |
| `locked/../in.csv`, `locked` not searchable | `PermissionError: [Errno 13] Permission denied` | **read `in.csv`** |
| `link/../name`, where `./name` is a directory | the file | `IsADirectoryError` |
| `in.csv/`, `in.csv/x` | `NotADirectoryError` | `FileNotFoundError` |

- `PythonFileOpening` now throws from the `errno` of the system's `open`, and `PythonOpenError` names the exception by it.
- `csvsql --query` asks `PythonPathExistence`, the system's `stat`, where csvkit asks `os.path.exists`.
- A database path in a `--db` URL is different: SQLAlchemy passes it through `os.path.abspath`, which takes `x/..` out of the text
  as .NET does, so csvkit opens `d.db` for `link/../d.db`, and so does snip.
- A link to a database whose own text holds `..`, behind a link to a directory, is followed by `SystemPathFollowing` off Windows.
  .NET's `ResolveLinkTarget` shortened that text too, so snip read, and would have changed, another database than csvkit.

## Consequences

A file still being written is read as far as it goes at that moment. A file that shrinks meanwhile ends early, as in Python, but
how much is still returned depends on the reader's buffer, which is larger in CPython. macOS was not measured; the unit tests run there in CI.
