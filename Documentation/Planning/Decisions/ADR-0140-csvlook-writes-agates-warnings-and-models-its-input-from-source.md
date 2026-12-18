# ADR-0140: csvlook writes agate's warnings and models its input from source

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-151)

## Context

BL-151 ports csvkit 2.2.0's csvlook, which runs agate 1.14.2's `Table.from_csv` and
`Table.print_table`. No csvkit binary runs in a lane (ADR-0066), so every choice below is read from
csvkit's, agate's, Babel's and CPython's source. Four things csvlook does depend on the Python
installation or on CPython internals rather than on csvkit's own text:

1. agate raises Python warnings (`RuntimeWarning` when the dialect sniffer finds no delimiter or the
   header is empty, `UnnamedColumnWarning`, `DuplicateColumnWarning`). CPython's default
   `showwarning` writes `<file>:<line>: <Category>: <message>` and the source line, and `<file>` is
   the absolute path of agate's module wherever pip installed it.
2. `from_csv` sniffs standard input with `sys.stdin.buffer.peek(sniff_limit)`, which sees only the
   bytes the text wrapper has not yet taken. After `-K` lines are read with `readline`, the wrapper
   has already taken whole 8,192-byte chunks (`TextIOWrapper._CHUNK_SIZE`).
3. `print_table` formats numbers with Babel's `format_decimal` in `default_locale('LC_NUMERIC')`.
4. Under `-u 2` CPython's reader returns floats, which agate's `Number` casts through `repr` and
   `Text` through `str`.

## Decision

1. **Warnings go to standard error in CPython's format, with agate's module path relative to its
   installation folder**: `agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect:
   Could not determine delimiter`, then `  kwargs['dialect'] = csv.Sniffer().sniff(sample)`. The
   line numbers and source lines are agate 1.14.2's. Only the folder before `agate/` differs from a
   real installation, and it cannot be known.
2. **Standard input's sample after `-K` starts after the chunks the skipped lines took**: at least
   one chunk of 8,192 bytes (UTF-8 counted), and as many as the skipped lines span. A character cut by
   the chunk edge is dropped, as `decode(..., 'ignore')` drops it. So a small piped input with `-K`
   sniffs an empty sample, warns, and reads commas, as csvkit does.
3. **Numbers are formatted with `en_US`'s symbols** (`,` groups, `.` is the point), the locale Babel
   uses when `LC_NUMERIC`, `LC_ALL` and `LANG` name none or `C` (`en_US_POSIX` has the same symbols
   for these patterns). Other locales are BL-208's, like `-L`'s.
4. **A float is typed and cast through its `repr`.** Boolean, date and time-delta casts reject a
   float in agate but may accept its `repr` text; that only differs when a column mixes unquoted
   numbers with quoted text that is a time delta or a date, and is accepted.

## Consequences

- csvlook's standard error matches csvkit's except for the installation folder in a warning.
- `Snip.Csvkit.Csvlook` holds the parts of agate it uses (`Table`, `from_csv`, `print_table`,
  `max_precision`, `deduplicate`) and Babel's `format_decimal`; another tool that needs them moves
  them to `Snip.Csvkit.Agate` under its own task.
