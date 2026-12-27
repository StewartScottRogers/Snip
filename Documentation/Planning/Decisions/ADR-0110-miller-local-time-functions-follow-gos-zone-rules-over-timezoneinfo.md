# ADR-0110: Miller's local-time functions follow Go's zone rules over TimeZoneInfo

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-200)

## Context

BL-200 ports Miller 6.24.0's twelve local-time functions (`sec2localtime`, `nsec2localtime`,
`sec2localdate`, `nsec2localdate`, `gmt2localtime`, `localtime2gmt`, `localtime2sec`,
`localtime2nsec`, `strftime_local`, `strfntime_local`, `strptime_local`, `strpntime_local`)
into `Snip.Miller.Dsl.Functions.UnitLibrary/Time`, translated from Miller's
`pkg/bifs/datetime.go` and `pkg/lib/time.go` (BSD-2-Clause) and `pkg/pbnjay-strptime` (MIT, its header). The pinned
Windows mlr has no zone database, so every answer was measured with the pinned mlr 6.24.0
Linux release under WSL (local zone America/Phoenix). Go's `time` package and .NET's
`TimeZoneInfo` differ in three places the functions show.

## Decision

- **Which zone.** A zone argument is read as Go's `time.LoadLocation` reads it: `""` and `UTC`
  are UTC, `Local` is the local zone, any other name goes to the context's
  `IMillerTimeZoneLookup`; no zone found is `(error)`. Without a zone argument the formatting
  functions use Go's `time.Local` (the host's zone, `TimeProvider.LocalTimeZone`, when `TZ` is
  unset; UTC when it is empty; else the zone `TZ` names, one leading `:` dropped), while the
  parsing functions use UTC when `TZ` is unset or empty, as pbnjay-strptime's `ParseLocal`
  does. A parsing function's zone argument must be a non-empty string; a formatting
  function's may be empty.
- **Wall time to instant.** A wall-clock time takes the offset Go's `time.Date` gives: the
  offset at the wall time read as UTC, then the offset at the instant that gives. A time in a
  spring-forward gap moves forward (`2017-03-12 02:30:00` in New York is `06:30Z`), a time in an
  overlap takes the earlier period (`2017-11-05 01:30:00` is EDT). An offset parsed with `%z`
  wins; a name parsed with `%Z` counts only when it is `UTC` or the zone's own abbreviation
  then, any other name means offset zero, as Go's parser does.
- **Abbreviations.** `TimeZoneInfo` carries no tz abbreviation, only `StandardName` and
  `DaylightName`. `%Z` writes that name when it looks like an abbreviation (2 to 6 ASCII
  letters, digits, `+` or `-`, as `JST`, `EDT` and `+03` are), else `UTC` for offset zero, else
  Go's numeric form (`+09`, `+0530`). Where the platform gives a long name (ICU's
  "India Standard Time"), Snip writes `+0530` where Go writes `IST`. Instants outside the years
  1 to 9999 take the zone's answer at the nearest end of that range.

## Consequences

The functions match the pinned mlr wherever the host's zone data gives the same offsets and
names. Exact abbreviations on every platform need the zone seam to carry them (from the
TZif data) - that is a change to `IMillerTimeZoneLookup`, outside this library's Time folder,
and is left to its own task (done since: ADR-0492). Unit tests use custom `TimeZoneInfo` zones with the measured
offsets and names, so they pass on Windows, Linux and macOS alike.
