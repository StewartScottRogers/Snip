# ADR-0552 — snip list reads the birth time on Linux with the C library's statx

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-996)

## Context

The gnu build of eza 0.23.5 on Linux (its musl build shows none, ADR-0572) shows a birth time wherever the file system records one (measured on overlayfs and tmpfs: a link has
its own, and `-X` shows its target's), and `-` where it records none (`/proc`, a Windows folder mounted into a container)
and where a seccomp filter refuses `statx`, with ENOSYS or EPERM; the other times stay. Snip takes `lstat` from the .NET
runtime's shim (ADR-0014), which gives a birth time on macOS and not on Linux, and the base class library's
`CreationTime` gives another time there when there is no birth time.

## Decision

- **`statx` through `libc`**, asking for the birth time alone, only on Linux and only for the birth time. Its structure is the
  same on every processor. The raw system call is not used: its number differs by processor.
- **Every failure is no birth time**: a refused call, a file system that does not set `STATX_BTIME` in the returned mask,
  and a C library without `statx` (glibc before 2.28, musl before 1.2.5). The rest of the row comes from `lstat` as before.
- **A time in a year no `DateTimeOffset` holds is no time**, for all four times. Such a time ended `snip list` in a crash.

## Consequences

With a musl older than 1.2.5 the created column is `-` even where the kernel could answer. A file time past the year 9999
shows `-` where eza writes the date.
