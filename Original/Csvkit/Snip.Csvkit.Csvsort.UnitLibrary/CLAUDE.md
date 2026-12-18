# Snip.Csvkit.Csvsort.UnitLibrary

csvsort: read a CSV into an agate table with inferred column types, sort its rows by columns
(`-c`, default all; `-r`, `-i`, nulls last) and write it back, or list the column names (`-n`). Part of
the csvkit port behind `snip csv`. The entry point is
`CsvsortTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/csvsort.py` and `csvkit/cli.py`, and agate 1.14.2's
`agate/table/from_csv.py`, `table/__init__.py`, `table/order_by.py`, `table/to_csv.py`, `utils.py`
(`NullOrder`, `letter_name`, `deduplicate`), `warns.py` and the data types' `csvify`, all MIT (see
`Snip.Csvkit.UnitLibrary/CLAUDE.md`); and CPython 3.14's comparison, `str.upper`, `repr(float)` and
`warnings` text (PSF, see `Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md`). No csvkit binary runs in a lane,
so every pinned output is a unit test that cites the source line.

## Parts

- `CsvsortArguments`: the parser (no `override_flags`; `-n`, `-c`, `-r`, `-i`, `-y`, `-I`) and what
  `main` reads (`-y -1` is no limit; the `get_column_types` arguments).
- Reading (`from_csv`), `order_by` (nulls last; a NaN ordered against a number raises `InvalidOperation`;
  a naive and an aware datetime raise `TypeError`; strings compare by code point), `to_csv` and the
  warnings are `Snip.Csvkit.Agate.UnitLibrary/Table` (ADR-0151).

## Kept on purpose

- A warning names its agate module relative to `site-packages` (`agate/utils.py:272: ...`): the
  install prefix before it differs per machine.
- Standard input's sniff sample models `f.buffer.peek` after `-K`: `TextIOWrapper` takes 8,192-byte
  chunks with raw reads, so `peek` starts at the next chunk boundary (an input shorter than that gives an
  empty sample and the `Could not determine delimiter` warning). Bytes are counted as UTF-8, and a pipe is
  assumed to deliver whole chunks.
- `str.upper` applies the unconditional `SpecialCasing.txt` mappings for the sharp s, the Latin and
  Armenian ligatures and the letters with no single upper-case form; Greek letters with
  ypogegrammeni keep .NET's simple mapping.
- Under `-u 2` a float is tested and cast as agate takes a float: only `Number` and `Text` accept it.
- `-L` takes any locale Babel 2.19.0 has CLDR 49 data for (ADR-0157); another ends with `UnknownLocaleError`.
- agate's `FieldSizeLimitError` is reported under that name (`CsvsortTool.AsPythonException`).
