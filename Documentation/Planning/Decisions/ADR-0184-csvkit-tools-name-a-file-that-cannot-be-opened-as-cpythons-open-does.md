# ADR-0184 — csvkit tools name a file that cannot be opened as CPython's open does

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-478)

## Context

ADR-0091's input layer translated only a missing file, a denied one and a directory. Any other
`IOException` from .NET ended `snip` with a stack trace: on Windows `snip csv csvcut q*.csv` with no
match, or a file another process holds locked. No csvkit installation exists to measure (ADR-0066).

## Decision

- `PythonOpenError.From` in `Snip.Csvkit.Arguments`' `Input/` turns .NET's exception into the
  `OSError` subclass and `[Errno N] text: 'path'` CPython gives. The class for each `errno` comes from
  `Objects/exceptions.c`, at tag v3.14.11 (ADR-0077's pin and licence, PSF License Version 2).
- On Windows `Modules/_io/fileio.c` opens with the C runtime's `_wopen`, so the `errno` is the
  runtime's. It was measured on Windows 11 by calling `_wopen` in `ucrtbase.dll`: an invalid name (123)
  gives 22, a sharing violation (32) 13, an unreachable server (53) 2, a path that is too long (206) 2,
  and a file's name ending in a slash (267) 22, where `PC/errmap.h` says `ENOTDIR`. Codes that could
  not be produced follow `PC/errmap.h`.
- Elsewhere .NET keeps the plain `errno`, reported with the system's own text, as CPython does with
  `strerror`. A name that is too long is `[Errno 36]` on Linux and `[Errno 63]` on macOS.
- `q*.csv` is a legal name on Linux and macOS, so there it is only missing: `FileNotFoundError`.

## Consequences

- Off Windows .NET reports `file.csv/x`, a path through a file, as a missing directory and drops the
  `errno`, so snip says `FileNotFoundError` where CPython says `NotADirectoryError: [Errno 20]`.
- On Windows .NET opens some paths over 260 characters that CPython refuses unless long paths are
  enabled, and names a component over 255 characters invalid (22) where CPython then says 2.
