---
id: BL-203
title: Port pytimeparse's parse into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-202]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/TimeParse, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Types/TimeParse]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-203 — Port pytimeparse's parse into Snip.Csvkit.Agate

## Goal

Snip.Csvkit.Agate's Types/TimeParse returns the seconds pytimeparse's parse(string) returns (an int, a float or None) for every format it accepts.

## Context

agate's TimeDelta.cast (agate/data_types/time_delta.py) calls pytimeparse.parse and builds a timedelta from its seconds. Confirm and record pytimeparse's licence first, pin its release in an ADR, then translate pytimeparse/timeparse.py (its regular expressions, the MULTIPLIERS table, the sign handling and the integer-or-float result). .NET's Regex stands in for Python's re: check each pattern's semantics that differ (\d and \s are Unicode in both; anchors and named groups). Split from BL-141 (agate's type inference), which was too big for one run. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067, ADR-0004. Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT and may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md); a library agate depends on has its licence confirmed and recorded, in an ADR and a README.md in the task's own Types/ folder (the library's CLAUDE.md is in no part task's touches, so parts can run in parallel), before its source is read (ADR-0003). No Python runs on a lane, so every expected value is pinned from the cited source with a unit test naming the function and line it pins. agate 1.14.2's pyproject.toml requires Babel>=2.0, isodate>=0.5.4, parsedatetime>=2.1,!=2.5 and pytimeparse>=1.1.5: the task that first ports one pins its exact release (the latest that range allows) in an ADR. Follow Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md (literal translation, each method cites what it ports, PythonException for errors).

## Acceptance criteria

- [x] pytimeparse's licence and pinned release are recorded in an ADR and in Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/TimeParse/README.md before its source is read.
- [x] Unit tests pin parse for each of pytimeparse's formats (e.g. 1:24, 1:24:30, 32m, 1h, 4 days 5 hours, 1.2 minutes, 5hr34m56s, a leading - and +), the int-or-float result, and None for text it does not match, each citing its source line.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates.

## Notes

- pytimeparse pinned at 1.1.10 (newest `pytimeparse>=1.1.5` allows, PyPI 2026-10-17); MIT, confirmed from the sdist's LICENSE.rst and recorded in ADR-0090 and Types/TimeParse/README.md before timeparse.py was read.
- Port: `PyTimeParse.Parse` (patterns, sign, format loop), `PyTimeParseSums` (the int, Decimal and float sums), `PyTimeParseSeconds` (int as BigInteger, or float). Reuses Types/Values' `PythonDecimal.TryParse`, `PythonDecimalContext.Fix` (28-digit `_fix`, Overflow) and `PythonStrings.Strip` without changing them.
- Decided: only the default `granularity="seconds"` is ported; agate's `TimeDelta.cast` never passes another (`_interpret_as_minutes` is unreachable from agate).
- Decided: Python's Unicode `\d` and `re.I` are matched by folding the text first (every Nd digit, astral ones too, to its ASCII digit; A-Z, U+0130, U+0131, U+212A, U+017F to the lower-case unit letter) and using ASCII patterns; `\s` is `[\s\x1c-\x1f]` (str.isspace). The values reach int()/Decimal()/float() only by digit value, so folding changes no result.
- Pinned CPython 3.14 behaviour beyond the module: `int()`'s 4300-digit limit (ValueError, caught, next format), `sum()`'s Neumaier compensation for floats, the default decimal context's 28-digit rounding and Overflow past Emax (raised, not caught). A multiplicand already past Emax raises before its digits are multiplied (a 1,000,001-digit field took 25 s otherwise).
- Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. Full build clean; fast tests green. No differential test: csvkit has no release binary (Inconclusive by design) and no Python runs on a lane, so every value is pinned from timeparse.py's cited lines.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: a7db43bd 5739df4a abfc4037.
- 2026-12-17: Doing -> Done. Snip.Csvkit.Agate's PyTimeParse.Parse returns pytimeparse 1.1.10's seconds (int, float or None) for every format
