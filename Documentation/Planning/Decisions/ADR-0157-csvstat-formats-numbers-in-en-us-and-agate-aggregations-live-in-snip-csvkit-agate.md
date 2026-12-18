# ADR-0157: csvstat formats numbers in en_US, and agate's aggregations live in Snip.Csvkit.Agate

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-153)

## Context

csvkit 2.2.0's csvstat (`csvkit/utilities/csvstat.py`) calls `locale.setlocale(locale.LC_ALL, '')` when it
is imported, then formats every finite statistic with `locale.format_string(--decimal-format, value,
grouping=True)`, so its thousands separator and decimal point follow the machine's `LANG`/`LC_*`. Its
statistics are agate 1.14.2's aggregations (`HasNulls`, `Count`, `Min`, `Max`, `Sum`, `Mean`, `Median` over
`Percentiles`, `StDev` over `Variance`, `MaxLength`, `MaxPrecision`), computed in Python's `decimal` default
context. No csvkit binary runs in a lane (ADR-0066), so the output is pinned from source.

## Decision

1. **The locale is `en_US`**: decimal point `.`, thousands separator `,`, grouping `[3, 3, 0]`, whatever the
   environment says. That is the locale the task and csvkit's documentation show, and agate's own number
   parsing in Snip defaults to `en_US` too (`AgateNumberLocale`). `locale.format_string` and the `%` operator
   (`PyUnicode_Format`, `PyOS_double_to_string`) are translated in `Snip.Csvkit.Csvstat.UnitLibrary/Formatting`,
   since only csvstat uses them.
2. **agate's aggregations go in `Snip.Csvkit.Agate.UnitLibrary/Aggregations/`**, beside the shared `Table`
   (ADR-0151), with the `decimal` arithmetic they need (`__add__`, `__sub__`, `__pow__` by 2, `__truediv__` by
   an `int`, `sqrt`, `normalize`, `__float__`) and `timedelta`'s `__add__`, `__truediv__` and `total_seconds`.
   agate's `NullCalculationWarning`, which csvstat silences, is not raised.
3. **`--json` is written by a small encoder in csvstat** for the values its rows hold, until BL-315 shares
   CPython's `json` encoder between the csvkit tools. Its `repr(float)` is `PythonFloatFormat.Repr` in csvstat:
   agate's `PythonFloat` stays internal, since making it public collides with csvjson's own `PythonFloat`.

## Consequences

- `snip csv csvstat` prints `1,000.75` where csvstat on an `en_US` machine does; on a machine whose locale
  groups differently (or a `C` locale, which does not group) the bytes differ from that machine's csvstat.
- Another csvkit tool that needs an aggregation (csvlook's and csvjson's do not today) reuses these.
