# ADR-0152: jq's date builtins answer as the Windows C runtime jq was measured on

- Status: Accepted; on Linux and macOS replaced by ADR-0211
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-219)

## Context

jq-1.8.2's date builtins are thin wrappers (src/builtin.c, MIT, BL-026) over the platform C library:
`gmtime`, `localtime`, `timegm` or `_mkgmtime`, `mktime`, `strftime` and `strptime`. So jq's answers
differ by operating system, in output and in error text. Only the Windows binary could be measured
on the lane's machine (`Get-UpstreamBinaries.ps1`, Windows 11, zone US Mountain Standard Time, and
`TZ=EST5EDT` for daylight saving time). Among what was measured on Windows:

- `gmtime` accepts 1969-12-31T12:00:00Z to 3001-01-19T21:59:59Z and gives Thursday for the twelve
  hours before the epoch; `localtime` accepts 0 to 14 hours before that upper limit.
- `mktime` (`_mkgmtime`) normalises fields, refuses a starting year outside 1969 to 3002 and any
  answer outside `gmtime`'s range, and returns -1 and -2 as failure values, which jq reports as
  "invalid gmtime representation" and "mktime not supported on this platform".
- `strftime` validates each field a conversion reads and fails ("unknown system failure") on one
  out of range, on an unknown conversion (`%k`, `%l`, `%P`, `%s`, `%-d`, ...), or on a result longer
  than jq's buffer (the format's bytes plus 100). `%c`, `%x`, `%X`, `%r` take the en-US forms; `#`
  drops leading zeros and gives the long date for `%x` and `%c`; `E` and `O` are ignored. `%z` and
  `%Z` name the local zone's standard time unless the fields came through `mktime` in daylight time.
- `strftime` sees the fields unnormalised; `strflocaltime` first runs them through `mktime`, which
  normalises them, or leaves them as they were when it fails.
- `strptime` is a NetBSD-derived one with its own rules (`%D` and `%x` read `%y/%m/%d`; no blanks
  skipped before a number; `%Z` takes any word; a day of the year past the year's end runs on
  through the month table), and jq recomputes the day of the week with its Gauss formula every time
  and the day of the year never.
- jq-1.8.2 no longer defines `date`, `dateadd` or `datesub`: they are compile errors.

## Decision

1. `Snip.Jq.Builtins.Dates` implements the Windows answers, from the BCL and measurement (the NetBSD
   strptime is not translated, ADR-0081), on every operating system. Each answer is pinned by a unit
   test from the Windows measurement, so the tests are platform-neutral.
2. The clock and the local time zone are one injected `TimeProvider` (`GetUtcNow`, `LocalTimeZone`);
   `%Z` names `TimeZoneInfo.StandardName` or `DaylightName`, which on Windows are the names the C
   runtime gives.
3. builtin.jq's `todate`, `fromdate`, `todateiso8601` and `fromdateiso8601` take no closure argument,
   so they are registered as C# builtins calling the same `strftime`, `strptime` and `mktime` code:
   the answers and errors are jq's, and the Evaluator's prelude needs no line from this library.
4. `date`, `dateadd` and `datesub` are not registered, as in jq-1.8.2.

## Consequences

- On Linux and macOS, jq-1.8.2 answers differently, and snip gives those answers since ADR-0211 (BL-316). Known
  differences, not measured when this was decided: the error texts `gmtime() requires numeric inputs` and `localtime()
  requires numeric inputs`; glibc's and Apple's wider time ranges (no -43200 or year-3001 limits,
  negative times for `mktime`); `timegm` normalising the fields before `strftime`, so `%a` follows
  the date rather than the given day of the week; glibc's C-locale `%c` (`Thu Mar  5 23:53:41
  2015`), `%x` (`03/05/15`), `%X` and `%r` (`11:53:41 PM`), its `%k`, `%l`, `%P`, `%s`, flags and
  widths, unknown conversions copied rather than failing, and `%z`/`%Z` of `+0000`/`GMT` for
  `strftime`; glibc's own `strptime` (blanks skipped before numbers, `%D` as `%m/%d/%y`) and jq
  computing the day of the year itself where the library did not; macOS recomputing both days.
  ADR-0211 records what was measured on Linux, and that macOS still is not.
- Garbage fields beyond what was measured (a day of the year over 365 for `%G`, a day of the week
  outside 0-6 for `%V`) follow glibc's ISO week algorithm, which agrees with the runtime wherever the
  fields are in range.
- Local `mktime` in a daylight-saving gap or overlap takes `TimeZoneInfo.GetUtcOffset`'s answer.
