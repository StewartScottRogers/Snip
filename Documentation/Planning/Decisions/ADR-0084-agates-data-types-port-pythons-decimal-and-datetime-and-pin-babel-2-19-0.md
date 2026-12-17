# ADR-0084 — agate's data types port Python's decimal and datetime by hand and pin Babel 2.19.0

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-202)

## Context

agate 1.14.2's `Boolean`, `Number` and `Text` (`agate/data_types/`) cast strings to Python
values: `Number` returns a `decimal.Decimal`, and the date and time types after them return
`datetime.date`, `datetime.datetime` and `datetime.timedelta`. The BCL's `decimal` keeps neither
`Decimal('1.50')`'s trailing zero nor an exponent past ±28, and its `DateTime` prints nothing like
`isoformat()`. `Number.__init__` also reads its group and decimal symbols from Babel
(`Locale.parse(locale).number_symbols`), a library agate requires as `Babel>=2.0`.

## Decision

- `Snip.Csvkit.Agate.UnitLibrary/Types/Values` ports `decimal.Decimal` from CPython 3.14's
  `Lib/_pydecimal.py` (PSF licence, ADR-0079): the `_parser` string grammar, `__str__`, and the
  multiplication by `Decimal('1')` or `Decimal('-1')` that `Number.cast` applies, with `_fix` in the
  default context (28 digits, `ROUND_HALF_EVEN`, `Emax` 999999). Exception text is the C `_decimal`
  module's (`[<class 'decimal.ConversionSyntax'>]`), as CPython runs the C module.
  `_pydecimal`'s `int()` 4300-digit limit is not ported: the C module that CPython runs has none.
- `datetime.date`, `datetime.datetime` (naive or with a fixed UTC offset) and `datetime.timedelta`
  are ported from `Lib/_pydatetime.py` for their `isoformat()` and `str()`.
- Babel is pinned at **2.19.0**, the newest release `Babel>=2.0` allows on 2026-12-17. Its licence is
  BSD-3-Clause (PyPI `license_expression`, its `LICENSE` file), which permits a derivative work
  that keeps its copyright notice and licence text. Babel's own source is not read for this task:
  the only value taken from it is `en_US`'s group symbol `,` and decimal symbol `.`, CLDR data that
  `Types/Values/AgateNumberLocale.cs` holds. Other locales are BL-208's, which extends that file
  from Babel 2.19.0's CLDR data.

## Consequences

- `Number.cast` returns a `PythonDecimal` whose `ToString()` is Python's `str()`, so csvkit's output
  of a number keeps its digits as agate keeps them.
- A locale other than `en_US` throws `NotSupportedException` until BL-208 lands.
- Whatever ships this library carries Babel's BSD-3-Clause notice once Babel data beyond `en_US`'s
  two symbols is ported.
