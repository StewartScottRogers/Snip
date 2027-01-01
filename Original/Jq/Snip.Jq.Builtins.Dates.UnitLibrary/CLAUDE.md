# Snip.Jq.Builtins.Dates.UnitLibrary

jq-1.8.2's date builtins: `now`, `mktime`, `gmtime`, `localtime`, `strftime/1`, `strflocaltime/1`,
`strptime/1`, and builtin.jq's `todate`, `fromdate`, `todateiso8601`, `fromdateiso8601`. Part of the jq
port behind `snip json`. `JqDateBuiltins.Register(catalogue, timeProvider, platform, zoneVariable)` adds them; the host
passes the clock, its `LocalTimeZone`, the `JqDatePlatform` whose jq build to answer as, `TZ`, where zone files are and the
`LC_TIME` locale (`JqTimeLocale`, which changes only macOS's `%x`), the only ambient state the builtins read.

- One builtin per file (`Jq<Name>Builtin`). The builtin.jq wrappers take no closure, so they are C#
  builtins calling the same code, and the Evaluator's prelude holds no date line. jq-1.8.2 removed
  `date`, `dateadd` and `datesub`: never register them.
- `JqCLibrary` is what one platform's jq gets from its C library; the builtins know no platform.
  - `JqWindowsCLibrary`, `JqWindowsStrftime`, `JqWindowsStrptime`: measured on the Windows binary
    (ADR-0152), never from NetBSD's strptime source.
  - `JqWindowsZone` is the zone Windows uses: `JqWindowsVariableZone` from `TZ` by the C runtime's own rules (ADR-0230),
    not POSIX ones, or `JqWindowsSystemZone` when `TZ` is unset.
  - `JqUnixZone` is the zone Linux and macOS use (ADR-0525): `JqLocalZone` picks `JqTzifZone` (a zone file, untrusted bytes),
    `JqPosixZone` (from `JqGlibcZoneText`, measured, or `JqAppleZoneText`, from Apple's published source and unmeasured) or,
    without a `JqZoneSource`, `JqDotNetZone`.
  - `JqGlibcCLibrary`, `JqGlibcStrftime`, `JqGlibcStrptime`: measured on the Linux binary (ADR-0211),
    never from glibc's source, which is LGPL.
  - `JqAppleCLibrary`, `JqAppleStrftime`, `JqAppleStrptime`, `JqAppleWeekNumbers`: measured on macOS 26 and
    explained by Apple's published source (ADR-0211). `JqAppleMktimeCornerTests` pins the `mktime` corners, which
    `DateBuiltins_OfTimesClocksSkip_MatchesJqOnMacOS` compares with jq on a Mac. Never call a macOS answer measured until a
    Mac gave it.
  - `JqUnixCLibrary` holds what glibc and Apple share, `JqStrptimeReader` what every strptime does.
- `JqTimeArray` is jv2tm, `JqBrokenDownTime` struct tm and tm2jv with jq's `set_tm_wday` and
  `set_tm_yday`, `JqCalendar` proleptic Gregorian day arithmetic.
- Pin every answer from a measurement. Tests pass the platform and the zone to
  `DateProgramRunner.Run`, so every platform's answers are tested on every OS.
- `glibc` keeps the last offset `mktime` found (`lastOffset`), so an hour clocks repeat depends on the
  call before it, as in jq: one `JqCLibrary` serves one run.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
