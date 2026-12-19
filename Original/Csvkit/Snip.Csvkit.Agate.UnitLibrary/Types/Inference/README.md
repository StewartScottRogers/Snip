# Types/Inference

agate 1.14.2's `Date`, `DateTime` and `TimeDelta` data types (`agate/data_types/date.py`,
`date_time.py`, `time_delta.py`) and `TypeTester` (`agate/type_tester.py`), and csvkit 2.2.0's
`CSVKitUtility.get_column_types` (`csvkit/cli.py`, lines 352-389), which builds the `TypeTester`
every csvkit tool infers column types with. They sit over the other `Types/` folders:
`ParseDateTime` and `ParseDateTimeNlp` (parsedatetime 2.6's `parseDT` and `nlp`), `Strptime`,
`IsoDate` (isodate's `parse_datetime`), `TimeParse` (pytimeparse) and `Values` (`Boolean`, `Number`,
`Text` and the Python values).

`timedelta(seconds=...)` follows CPython 3.14's C module (`Modules/_datetimemodule.c`:
`delta_new`, `accum`, `microseconds_to_delta_ex`), the one CPython uses.

csvkit passes `Date` and `DateTime` no `locale` and `DateTime` no `timezone`, so neither argument is
ported. `DateTime`'s source time, today at midnight, is read from an injected `TimeProvider`.

## Licences

- agate and csvkit: MIT (`Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md`).
- CPython 3.14: Python Software Foundation License Version 2 (the library's `CLAUDE.md`).
- No other library's source was read for this folder.
