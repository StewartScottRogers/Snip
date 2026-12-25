# ADR-0445 — snip find asks the system what a file is and whether its user may execute it

- **Status:** Accepted
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-786)

## Context

`snip find -t` took every entry that was no directory or link for a file, and any execute bit for `-t x`; on Windows `-t x` kept nothing.

Measured with fd 10.5.2 for Linux, as an ordinary user and as root, and for Windows:

- fd tells pipes, sockets and devices apart by the type the folder records, also in a folder that may be listed but not searched.
- On Linux `-t x` keeps what the user running fd may execute: not a file of mode 610 the user owns; for root any file with an execute bit.
- `-t x` adds regular files to the types named, and then judges every type by the same question: `-t x -t d` keeps folders the user may
  enter, `-t x -t p` pipes, `-t x -t l` links by what they lead to.
- On Windows a file counts when its own name ends in `.exe`, `.com`, `.bat` or `.cmd`, in lower case, or has no extension, and Windows
  opens it for execution. `RUN.EXE`, `s.ps1` and `a.exe.txt` do not count; `.profile` and a text file `file` do. PATHEXT and the file's
  contents decide nothing. A link is judged by its own name. No app execution alias counts. A folder counts by its permissions alone.

fd asks its `faccess` crate, which is MIT licensed (`Documentation/Product/Upstreams/Fd.md`).

## Decision

- **The entry's status tells its kind on Linux and macOS.** When it cannot be read, the folder is listed once more for the types it
  records, once for each folder in a search.
- **`faccessat` with the effective user answers `-t x`** on Linux and macOS, as in fd.
- **On Windows the same name rule applies, and then the entry is opened with `FILE_GENERIC_EXECUTE` alone**, through which nothing can be read.
  fd checks a folder with `AccessCheck`; opening it asks Windows the same. A name kept for a device, such as `NUL`, is refused without
  opening it; fd lists none either.
- **Nothing else is opened.** Only `-t e` looks into folders, as in fd.
- **The name is checked first, as in fd, and only what a `-t` asks is read**: no status for a search without `-t` or with only `-t d` and
  `-t l`, and one for each other entry with `-t f`, where there were two.

## Consequences

- A pipe, socket or device deleted between the listing and the look at it is taken for a file; fd remembers its type.
- The audit of side effects lets `CreateFileW` ask for execute access, which changes nothing.
