# Snip.Csvkit.Agate.UnitLibrary

agate 1.14.2 and the CPython 3.14 modules under it, ported for the csvkit tools behind `snip csv`.
`Csv/` holds agate's `csv_py3.py` (reader, writer, sniffer, line numbers, field size limit) over
CPython's `csv` module (`Modules/_csv.c`, `Lib/csv.py`). Type inference (BL-141) goes in its own folder.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licences

agate is MIT (see `Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md`). CPython 3.14 is under the
Python Software Foundation License Version 2, confirmed from `LICENSE` at tag v3.14.0 (ADR-0003),
which permits preparing derivative works provided the PSF copyright notice is retained:
"Copyright (c) 2001 Python Software Foundation; All Rights Reserved". Whatever ships this library
carries that notice beside csvkit's and agate's.

## Rules

- Translate the source literally: each method cites the CPython or agate function it ports.
- Text is counted in code points, as CPython's `str` counts it; a field size limit is in code points.
- Python values: a field read is a `string`, a `double` (float) or `null` (None); a field written
  that is neither a string nor None is written as Python's `str()` of it.
- Each Python exception keeps its type name (`PythonException.TypeName`) and CPython's exact text.
