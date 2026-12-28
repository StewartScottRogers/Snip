# ADR-0211 — jq's date builtins answer as each platform's own jq build

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-316; macOS measured and corrected by BL-595)

## Context

jq's date builtins are thin wrappers over the C library, so jq-1.8.2 answers differently on Windows, Linux and macOS.
ADR-0152 gave every platform the Windows answers, the only ones measured then.

- **Linux was measured** on 2026-12-22: the pinned `jq-linux-amd64`, which links glibc statically, in a container, on
  single programs and then on generated ones. jq's own `src/builtin.c` is MIT (BL-026). glibc's source is LGPL and was
  not read.
- **macOS was measured** on 2026-12-24 (BL-595) on a GitHub Actions runner: macOS 26.7.3 on arm64, the pinned
  `jq-macos-arm64`, and `jq-macos-amd64` under Rosetta, over 1,662 programs. Until then its answers came only from the
  `__APPLE__` branches of jq's `src/builtin.c` and from Apple's published Libc-1752.120.2 (`stdtime/FreeBSD`: `strftime.c`, `strptime.c`, `timelocal.c`,
  `localtime.c`). Their headers were checked first: BSD licences, and the public domain for `localtime.c`.

## Decision

- `JqDateBuiltins.Register` takes a `JqDatePlatform`, and `snip json` picks it from the runtime identifier (`win`,
  `osx`, and Linux for anything else). Each platform is one `JqCLibrary`, testable on every operating system.
- **Linux** follows the measurements, oddities included: the instant given for an hour clocks repeat depends on the
  `mktime` before it, `%Ey` skips a number first, a second `%O` number fails, `SunMon` is one Monday for `%a`, and a
  week 0 that starts before January gives month -1.
- **macOS** follows the measurements, written independently; Apple's source explains them. Measuring corrected:
  - An hour clocks skip is an hour later, not a failure. Apple's Libc is built with the retry its source calls `PCTS`,
    which takes a time it cannot find as standard time.
  - Local fields `mktime` cannot make, such as any before 1900, have the standard zone's name and offset, not none.
  - `%W` and `%V` of a day out of range, the last year `tm_year` holds, a second blank before `%e`, and `%Ob` and `%Oh`,
    which match nothing in `strptime`.
  - NaN is the epoch on Apple silicon (`nan|gmtime` is `[1970,0,1,0,0,null,4,0]`) and an error on Intel, the only
    difference between the two builds: `JqDatePlatform` has a value for each.
- Three `mktime` corners followed Apple's source alone until BL-814: a skipped hour whose seconds are out of range, one
  before 1970, and a time skipped by a change of standard offset. `DateBuiltins_OfTimesClocksSkip_MatchesJqOnMacOS`
  compares them with jq in real zones, and all six cases passed on the macOS Integration job (run 52048632699, commit
  6325219d) with no change to snip. `JqAppleMktimeCornerTests` pins them on every operating system.
- **Locale** (BL-816). On macOS, `%x` and `%Ex` are `%m/%d/%Y` in `en_US.UTF-8` and `%m/%d/%y` otherwise, in `strftime`
  and `strptime`; `%c`, `%X`, `%r` and the English names measured the same as in C. The locale is the first of `LC_ALL`,
  `LC_TIME` and `LANG` that is set and not empty, as POSIX has `setlocale` choose it, read through `UserSettingsGate`, so
  an MCP call is in the C locale (ADR-0440). Other languages are not taken on: their names were measured on no Mac.
- A NUL ends the text and the format on every platform, as measured on all three.
- The date differential tests run on every platform that has jq, with `LC_ALL=C`. The Integration tests workflow
  installs jq on Linux and, since BL-814, on macOS (ADR-0015); on Windows they end Inconclusive there.
  Before these corrections they were run on the measuring Mac: 11 of 13 passed, and the two that failed were the skipped hour, since corrected, and `%x` in the runner's `en_US.UTF-8`.

## Known differences

- **Zones .NET gives.** A program using `Snippy.Snip.Api` without invariant globalization gets .NET's long zone names in `%Z`
  where the zone comes from `TimeZoneInfo`. On Linux and macOS it comes from zone files and `TZ` instead (ADR-0525).
- **Locales.** jq calls `setlocale`; snip answers as the C locale but for one case, `%x` on macOS in `en_US.UTF-8`
  (see Locale). Left different: every other locale, whose date format and day, month and AM/PM names are not written, and
  on macOS also every other name of the English one (such as `en_US` or `en_US.ISO8859-1`) and `%+` in `en_US.UTF-8`,
  which were not measured; and Linux and Windows in any locale but C, also not measured. Apple's `setlocale(LC_ALL, "")`
  keeps the C locale when any category names a locale the system lacks; snip looks at `LC_TIME`'s variables alone.
- **macOS aborts.** jq's `set_tm_yday` ends the process on an `assert` (exit code 134) when `strptime` reads a `%j` that
  is not the day of the year of the date read, as a lone `%j` never is; snip answers instead, since its .NET API and
  MCP server must not end their host.
- **Not measured:** NaN on Linux on arm64.
