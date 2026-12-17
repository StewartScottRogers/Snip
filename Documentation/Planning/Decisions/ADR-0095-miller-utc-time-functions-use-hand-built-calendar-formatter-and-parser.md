# ADR-0095: Miller's UTC time functions use a hand-built calendar, formatter and parser

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-199)

## Context

BL-199 ports Miller 6.24.0's time functions that need no time zone (`strftime`, `strptime`,
`sec2gmt`, `datediff`, the dhms/hms conversions, the clock functions) into
`Snip.Miller.Dsl.Functions.UnitLibrary/Time`. Miller formats with lestrrat-go/strftime plus its
own letters, parses with a strptime of its own, and handles years `DateTime` cannot hold
(year 0, negative years, years past 9999). Every rule below was measured on the pinned mlr
with `mlr -n put 'end{print ...}'`.

## Decision

- **Calendar.** `MillerUtcTime` breaks an epoch second count into calendar fields with the
  days-from-civil arithmetic on 64-bit integers, so every year a seconds count reaches works.
  A float time takes `floor` for its seconds and truncates the fraction to nanoseconds.
- **strftime.** One table of letters (`MillerStrftimeFormatter`). `%1`..`%9` write seconds with
  that many decimals and swallow a following `S`; `%N` and `%O` write nanoseconds; `%s` writes
  epoch seconds; an unknown letter, `%0` or a trailing `%` is `(error)`.
- **strptime.** `MillerStrptimeParser` reads numbers from one digit up to their width, names
  without regard to case, `%Z` as upper-case letters it ignores, `%z` as `+hhmm`, and fields
  the format omits default to 0000-01-01T00:00:00. `%S` takes a `.` or `,` fraction only after
  two digits and only up to the next format character, as mlr does. `%s`, `%U`, `%N` and the
  other letters mlr rejects are `(error)`. `gmt2sec`/`gmt2nsec` are this parser with
  `%Y-%m-%dT%H:%M:%SZ`, which matches every measured gmt2sec answer.
- **Durations.** The text parsers read as Go's `Sscanf` does (`GoScanner`). `fsec2dhms` and
  `fsec2hms` round to microseconds half to even before splitting, which is what the measured
  `59.9999999`, `1.0000005` and `0.0000005` answers need.
- **uptime.** `MillerFunctionContext` gains `StartTimestamp`, read from its `TimeProvider` when
  the host makes the context at program start; `uptime` and `upntime` measure from it, so the
  clock stays injected.

## Consequences

The local-time task reuses the formatter and parser with a zone offset. Years beyond what a
double maps to a 64-bit seconds count (`strftime(1e300, ...)`) are not matched.
