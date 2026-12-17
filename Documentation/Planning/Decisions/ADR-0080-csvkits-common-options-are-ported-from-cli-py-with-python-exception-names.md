# ADR-0080 — csvkit's common options are ported from cli.py, with Python's exception names and CPython 3.14's quoting choices

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-143)

## Context

Every csvkit 2.2.0 tool builds on `CSVKitUtility` (`csvkit/cli.py`): the common options and
`override_flags`, the reader and writer keyword arguments, `-K`, `-n`, column identifiers and
an exception handler that replaces Python's traceback. No csvkit installation exists to measure
(ADR-0066), so the port reads the 2.2.0 source. Three points are not settled by the source alone:
which `QUOTING_CHOICES` CPython 3.14 gives, what `-v` prints where Python prints a traceback, and
what type name an exception raised by the C# port carries.

## Decision

- The common layer lives in `Snip.Csvkit.Arguments` (`Common/`), beside the argparse port it
  builds on, and references `Snip.Csvkit.Agate` for the dialect, reader and `PythonException`
  types; `Snip.Csvkit.Agate` lets it see its internal Python text helpers so names print as
  Python prints them.
- `QUOTING_CHOICES` is `sorted(csv.QUOTE_*)` under CPython 3.14: 0 to 5, since `QUOTE_STRINGS`
  and `QUOTE_NOTNULL` arrived in 3.12. `-u` accepts all six and its usage reads `{0,1,2,3,4,5}`.
- An exception carries its Python type name (`PythonException.TypeName`), module-qualified as a
  traceback prints it (`_csv.Error`, `csvkit.exceptions.ColumnIdentifierError`). Without `-v`
  the handler writes `<__name__>: <message>`, the unqualified name; a `UnicodeDecodeError` (or
  .NET's `DecoderFallbackException`) writes the encoding hint; any other .NET exception uses its
  .NET type name. Exit status is 1, Python's for an uncaught exception.
- With `-v`, Python prints the whole traceback; the port has no Python frames to print, so it
  writes only the traceback's last line: the qualified name, then `: <message>` unless the
  message is empty. That is the line a script matches on; the frames above it are a known gap.
- `-z` past a C long raises `OverflowError` at 64 bits (Linux and macOS); CPython on Windows,
  whose C long is 32 bits, raises it from 2^31. The port takes the 64-bit answer everywhere.
- `_expand_args` (Windows-only glob, `~` and variable expansion of every argument) is its own
  task, BL-224, since it needs Python's `glob` and `ntpath.expandvars` ported over the file system.

## Consequences

Each tool's task wires `CommonOptions.CreateParser`, `CommonArguments`, `ColumnSelection`,
`ColumnNameListing` and `CsvkitExceptionHandler` rather than repeating cli.py. A tool run with
`-v` differs from csvkit's stderr by the traceback frames only.
