# Snip.Jq.Builtins.Dates.UnitLibrary

jq-1.8.2's date builtins: `now`, `mktime`, `gmtime`, `localtime`, `strftime/1`, `strflocaltime/1`,
`strptime/1`, and builtin.jq's `todate`, `fromdate`, `todateiso8601`, `fromdateiso8601`. Part of the jq
port behind `snip json`. `JqDateBuiltins.Register(catalogue, timeProvider)` adds them; the host passes
the clock and its `LocalTimeZone`, the only ambient state the builtins read.

- One builtin per file (`Jq<Name>Builtin`). The builtin.jq wrappers take no closure, so they are C#
  builtins calling the same code, and the Evaluator's prelude holds no date line. jq-1.8.2 removed
  `date`, `dateadd` and `datesub`: never register them.
- The C library is reimplemented from measurement of the pinned Windows binary (ADR-0147), never
  from NetBSD's strptime source: `JqTimeConversions` (gmtime, localtime, `_mkgmtime`, `mktime`, with
  that runtime's ranges), `JqStrftime` (UCRT conversions, field checks, en-US forms, jq's buffer),
  `JqStrptime` (NetBSD-derived behaviour), `JqTimeArray` (jv2tm), `JqBrokenDownTime` (struct tm,
  tm2jv), `JqCalendar` (proleptic Gregorian day arithmetic).
- Linux and macOS answers differ and are not yet implemented (ADR-0147, BL-303). Pin every answer
  from a measurement; tests run one zone through `FixedClock` (Arizona as measured, or `TZ=EST5EDT`).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
