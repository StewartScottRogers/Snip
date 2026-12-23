# ADR-0230 — snip json reads TZ on Windows as the Universal C Runtime does

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-396)

## Context

jq's local-time builtins use the C library's zone. On Windows that library is the Universal C Runtime, which reads
`TZ`; .NET's `TimeZoneInfo.Local` does not, so snip answered in the system zone. On Linux and macOS .NET reads `TZ`
itself (ADR-0211).

The pinned jq-1.8.2 was run on 2026-12-22 under about 100 values of `TZ`, malformed ones included, and for the start and
end of daylight saving time of 79 years in seven zones. Microsoft documents the form as `tzn[+|-]hh[:mm[:ss]][dzn]`.
Measured, the runtime refuses nothing:

- An unset or empty `TZ` means the system zone.
- The first three characters are the standard name, whatever they are. Then come an optional `-` (east of UTC), the hours,
  and after a `:` each the minutes and seconds, with no limits: `EST5:99` is 6 hours 39 minutes, `EST25` 25 hours. The
  numbers are C's `atol`, in 32-bit arithmetic that wraps.
- Any text left turns daylight saving time on, its first three characters being the name. So `America/New_York` is `Ame`
  at UTC and `ric` an hour ahead in summer, and the rule in `EST5EDT,M3.2.0,M11.1.0` is not read.
- Daylight saving time is one hour, by the United States' rule in every zone: from 2007 the second Sunday of March to
  the first of November, and for all earlier years the first Sunday of April to the last of October.
- `mktime` reads a local time as standard time and takes off an hour when that instant is in daylight saving time: 02:30
  in the skipped hour is 01:30, and 01:30 in the repeated hour is the second one.
- Fields `mktime` refuses are written with the daylight name and offset, even in a zone that has neither (`IST-5:30`
  gives an empty `%Z` and `+0630`). With `TZ` unset, a zone without daylight saving (US Mountain Standard Time) gives its daylight name and `-0700`.

## Decision

- `JqDateBuiltins.Register` takes the value of `TZ` beside the clock. Only the Windows library reads it.
- `JqWindowsZone` is the zone that library uses: `JqWindowsVariableZone` from `TZ`, or `JqWindowsSystemZone` over the
  clock's `TimeZoneInfo`. A `TimeZoneInfo` built from `TZ` was rejected: it holds no seconds, nothing past 14 hours and
  another answer for the skipped hour.
- The parser stays the runtime's own. It cannot serve POSIX `TZ` strings on Linux and macOS (BL-596): it takes any three
  characters as a name and ignores the rule.

## Known differences

- **Characters outside ASCII in `TZ`.** The runtime reads them in the system's ANSI code page, so jq writes one U+FFFD for
  most, and `?` for one the code page lacks. snip writes U+FFFD for each.
- **Offsets of twelve days or more**, within three days of either end of the runtime's range (1970 or 3001): the runtime
  leaves days such as 42 January, snip gives the true date.
- **System zones with daylight saving time**, `TZ` unset: the offset written for fields `mktime` refuses follows the
  zone's current rule, and the skipped hour is `TimeZoneInfo`'s answer (ADR-0152). Neither was measured: the zone
  measured in has no daylight saving time.
