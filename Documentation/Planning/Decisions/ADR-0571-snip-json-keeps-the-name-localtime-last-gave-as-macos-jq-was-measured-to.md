# ADR-0571 — snip json keeps the name localtime last gave, as macOS jq was measured to

- **Status:** Accepted
- **Date:** 2026-12-28
- **Decided by:** Claude under Stewart's delegation (BL-1004)

## Context

The macOS differential tests of ADR-0525's zone files and `TZ` strings ran on a Mac for the first time and failed for times in
1874, which Apple's `mktime` does not make:

- jq wrote `%Z` as the name of the instant (`LMT` in New York, Dublin and Monrovia, `MMT` in Kolkata), snip the zone's present
  standard name.
- For `AAA-10BBB,M10.1.0,M4.1.0/3`, a southern zone, jq gave standard time at second 0, snip daylight saving time.

## Decision

- `JqAppleCLibrary` remembers the name of the last standard time `localtime` converted, as `tzname[0]` does, and writes it for
  fields `mktime` refuses. Before any conversion it writes the zone's standard name.
- A `TZ` string of macOS has no daylight saving time before the first change of 1970, not only before 1970.

## Not measured

- What fields given as an array, not as seconds, take after `localtime`: they share the same memory here.
- Whether `mktime` or `strptime` also move `tzname[0]`; they do not here.
