# ADR-0211 — jq's date builtins answer as each platform's own jq build

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-316)

## Context

jq's date builtins are thin wrappers over the C library, so jq-1.8.2 answers differently on Windows, Linux and macOS.
ADR-0152 gave every platform the Windows answers, the only ones measured then.

- **Linux was measured** on 2026-12-22: the pinned `jq-linux-amd64`, which links glibc statically, in a container, on
  single programs and then on generated ones. jq's own `src/builtin.c` is MIT (BL-026). glibc's source is LGPL and was
  not read.
- **macOS was not measured**: there was no Mac. Its answers come from the `__APPLE__` branches of jq's `src/builtin.c`
  and from Apple's published Libc-1752.120.2 (`stdtime/FreeBSD`: `strftime.c`, `strptime.c`, `timelocal.c`,
  `localtime.c`). Their headers were checked first: BSD licences, and the public domain for `localtime.c`.

## Decision

- `JqDateBuiltins.Register` takes a `JqDatePlatform`, and `snip json` picks it from the runtime identifier (`win`,
  `osx`, and Linux for anything else). Each platform is one `JqCLibrary`, testable on every operating system.
- **Linux** follows the measurements, oddities included: the instant given for an hour clocks repeat depends on the
  `mktime` before it, `%Ey` skips a number first, a second `%O` number fails, `SunMon` is one Monday for `%a`, and a
  week 0 that starts before January gives month -1.
- **macOS** is written independently from the behaviour of that source, and its tests say they are not measured.
- The date differential tests run on Windows and Linux. They stay off macOS until its answers are measured.

## Known differences

- **Zones .NET cannot give.** `TimeZoneInfo` has no historical abbreviations and rounds offsets to minutes (New York in
  1874 is `-0456 LMT` in jq, `-0457 EST` here). It reads a POSIX `TZ` such as `IST-5:30`, or an unknown zone, as UTC;
  jq honours the first and gives the second its own name. A program using `Snippy.Snip.Api` without invariant
  globalization gets .NET's long zone names in `%Z`.
- **C locale only.** jq calls `setlocale`; another locale's names are not written.
- **macOS aborts.** By its source, jq's `set_tm_yday` ends the process on an `assert` for some formats, such as a lone
  `%j`; snip answers instead.
- Not looked at: a NUL inside a format, and NaN on arm64, which converts to an integer differently from x64.
