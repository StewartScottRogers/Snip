# Types/Values

agate 1.14.2's `DataType` null handling and its `Boolean`, `Number` and `Text` types
(`agate/data_types/base.py`, `boolean.py`, `number.py`, `text.py`), and the Python values the type
tasks share: `decimal.Decimal` (`PythonDecimal`, from CPython 3.14's `Lib/_pydecimal.py`),
`datetime.date`, `datetime.datetime` and `datetime.timedelta` (from `Lib/_pydatetime.py`).

## Licences

- agate: MIT (`Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md`).
- CPython 3.14: Python Software Foundation License Version 2 (ADR-0079, the library's `CLAUDE.md`).
- Babel 2.19.0, which agate's `Number` reads its number symbols from: BSD-3-Clause, confirmed and
  pinned in ADR-0086. Only `en_US`'s group symbol `,` and decimal symbol `.` are taken
  (`AgateNumberLocale.cs`); Babel's source has not been read.
