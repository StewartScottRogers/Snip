# ADR-0170 — Snip.Csvkit.Sql's date functions follow the observed shell, and are NULL where local time is undefined

- **Status:** Accepted
- **Date:** 2026-12-21
- **Decided by:** Claude under Stewart's delegation (BL-319)

## Context

`lang_datefunc.html` (SQLite 3.50.4) names the time values, modifiers and substitutions, but is silent on much that a
query can see: hour 24, `2023-02-31`, a time zone on a time without a date, fractions of a month, and which year stands
in for one outside 1970 to 2037 under `localtime`. No SQLite source is read (the library's CLAUDE.md), so the answers
come from the sqlite3 3.50.4 shell. Section 5 calls results outside 0000-01-01 to 9999-12-31 undefined. There the
shell's `localtime` and `utc` answer from an unrelated date: `datetime(5373485,'localtime')` is `1999-12-31 19:00:00`
under `TZ=EST5EDT`.

## Decision

- Everything the shell shows for a time inside its range (-4713-11-24 12:00 to the end of 9999) is matched, quirks
  included, such as `timediff('2023-02-01 00:10','2023-01-30 24:30')` being `+-001-11-30 23:40:00.000`. Each quirk is
  described where the code does it, and pinned by a test row that says "observed".
- `localtime` and `utc` of an instant outside that range are NULL, as every other function of such an instant is.
- `now` and the local time zone come from an injected `TimeProvider`; the built-in functions use `TimeProvider.System`.
  Time zone rules are therefore .NET's, which know a zone's history where the C library may not (section 5).

## Consequences

- Random calls (four runs of 100,000, seeds 21 and 22, half of them with `localtime` and `utc`) differed from the shell
  in 17, each only in the last digit of a REAL written as text, which `SqlRealText` and `SqlDecimalDigits` write.
- A query that relied on the shell's answer for local time outside the range gets NULL instead.
