# ADR-0079 — agate's CSV layer is ported from CPython's csv source under the PSF licence

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-140)

## Context

agate 1.14.2's `agate/csv_py3.py` is a thin wrapper: the reading, writing and sniffing csvkit
relies on are CPython 3.14's `csv` module, the C state machine in `Modules/_csv.c` and the
`Sniffer` in `Lib/csv.py`. ADR-0066 makes CPython 3.14 part of csvkit's oracle, but CPython's
licence had not been recorded (ADR-0003), and Python values (floats, None, per-process settings)
have no direct C# form.

## Decision

- CPython 3.14 is under the Python Software Foundation License Version 2, confirmed on 2026-12-17
  from `LICENSE` at tag v3.14.0. It permits preparing derivative works provided the notice
  "Copyright (c) 2001 Python Software Foundation; All Rights Reserved" is retained. The port reads
  and translates `Modules/_csv.c` and `Lib/csv.py` at v3.14.0, and agate's `csv_py3.py` and
  `exceptions.py` at 1.14.2, into `Snip.Csvkit.Agate.UnitLibrary/Csv`.
- Text is handled in code points, as CPython's `str` is: a surrogate pair is one character for
  the field size limit and for a one-character delimiter, quote or escape character.
- A field read is a `string`, a `double` or `null`; all six quoting styles (0 to 5, including
  3.12's `QUOTE_STRINGS` and `QUOTE_NOTNULL`) are ported, since their reading and writing rules are
  a few lines each. A written field that is not a string or None is written as Python's `str()` of
  it (`True`, `repr(float)`), and counts as a number under `QUOTE_NONNUMERIC` when it is a .NET
  numeric type or `bool`.
- `csv.field_size_limit` is process-wide in CPython; here it is a reader argument, since each csvkit
  tool sets it once before reading. agate's reader raises `AgateFieldSizeLimitException` with
  agate's text in place of CPython's `field larger than field limit (N)`.
- Python exceptions keep their type name and CPython's exact text (`PythonException.TypeName`).
- Python's regular expression `\w` is written `[\p{L}\p{N}_]` in the sniffer's patterns, the
  letters, numbers and underscore that `str.isalnum` counts, rather than .NET's wider `\w`.
- agate's `DictWriter` is not ported with the reader, writer, `DictReader` and sniffer BL-140 names;
  a tool task that needs it adds it beside them.

## Consequences

- Whatever ships `Snip.Csvkit.Agate` carries the PSF notice beside csvkit's and agate's MIT notices.
- Behaviour is pinned by unit tests citing the CPython or agate function, not measured, until a
  Python installation is supplied (ADR-0066).
