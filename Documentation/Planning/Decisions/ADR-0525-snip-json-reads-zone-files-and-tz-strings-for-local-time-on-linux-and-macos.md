# ADR-0525 — snip json reads zone files and TZ strings for local time on Linux and macOS

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-596)

## Context

jq's local-time builtins ask the C library, which reads tz database files and the `TZ` variable. `TimeZoneInfo` has no historical
abbreviations, rounds offsets to whole minutes and reads a POSIX `TZ` such as `IST-5:30` as UTC (ADR-0211, Known differences).

- **glibc was measured** with the pinned `jq-linux-amd64` in a container: about a hundred values of `TZ`, `TZDIR`, and hand-made
  zone files. Its source is LGPL and was not read.
- **Apple's Libc was not measured.** Its published `localtime.c` (Libc-1752.120.2, public domain, as its header says) was read.

## Decision

- `JqDateBuiltins.Register` takes a `JqZoneSource`: how to read a file, and `TZDIR`. `snip json` passes the disk's. On Linux and
  macOS the zone then comes from `/etc/localtime`, the file `TZ` names, or `TZ` read as a POSIX string. Without a source, and
  when `TZ` is unset and `/etc/localtime` cannot be read, the clock's zone answers as before. Windows is unchanged (ADR-0230).
- **glibc** refuses no string: it keeps what it could read (`Bogus/Zone` is `Bogus` at no offset), an empty `TZ` is the file
  `Universal`, and in a POSIX string a change before 1970 is taken to be that day of 1970.
- **macOS** takes a whole string or gives UTC, ignores `TZDIR`, needs an offset, and has no daylight saving time from a string
  before 1970.
- Daylight saving time without rules changes on today's United States days. The C libraries first try the `posixrules` file,
  which gives the same from 2007 to 2037 where the standard offset is New York's; with another offset the hours beside a change differ.
- The path comes from `TZ` and the file's bytes are untrusted. Only a file of 1 byte to 1 MiB is opened, so never a pipe or a
  device; every count of a file is checked before it is used; offsets past a week are refused; and glibc's search for a
  wall clock's time gives up after eight offsets. Nothing is written, so no `SideEffectGate` is asked.
- The reader stays in `Snip.Jq.Builtins.Dates`. `snip data` has its own, which answers as Go does (ADR-0492, ADR-0498): the
  two choose differently before a file's first change and read a closing string differently.

## Known differences

- The unusual cases in `KnownDifferences.txt`.
- macOS answers from zone files and strings are unmeasured until the differential tests have run on a Mac.
