# ADR-0492: snip data reads a zone's abbreviation from its tz database file

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-251)

## Context

`TimeZoneInfo` carries no tz abbreviation (ADR-0110), so `%Z` wrote `+0530` where mlr 6.24.0 writes `IST`. The pinned
Linux mlr was measured over ten zones at five instants from 1811 to 2128: it writes the database's abbreviation, `LMT`
before a zone's first change too, and answers `(error)` to `/etc/localtime` and `../x`.

## Decision

- `IMillerTimeZoneLookup.FindAbbreviation` gives the abbreviation at an instant. `%Z` prefers it and otherwise keeps
  ADR-0110's fallback.
- `snip data` reads it from the zone's file under `/usr/share/zoneinfo` (TZif version 2 or later): the listed change in
  force, and after the last one the closing POSIX `TZ` string, whose standard or daylight name is chosen by the offset
  `TimeZoneInfo` gives. Each file is read once a run. A file that cannot be read or understood gives no abbreviation.
- A zone name comes from a program's text. A name that starts with `/` or `\`, or holds `..` or a NUL, is refused before
  anything is looked for, as Go's `time.LoadLocation` refuses it, so the file read above never leaves the database. .NET 10
  refused `/tmp/x` and `../../../tmp/x` when tried, but snip does not rest on that. Links the database itself holds are followed.
- Windows has no database (ADR-0267), so nothing changes there. A database `ZONEINFO` or `GOROOT` names is ADR-0498's.

## Consequences

`%Z`, and a `%Z` parsed by `strptime_local`, agree with mlr for named zones and the local zone on Linux and macOS.
`TZDIR`, which .NET obeys and Go does not, moves .NET's offsets but not the folder the names are read from.
`snip json` has its own zone code and is not changed (BL-596).
