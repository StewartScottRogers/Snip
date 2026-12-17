# ADR-0117: csvgrep translates Python `re` patterns to .NET, raising CPython's errors

Status: Accepted. Decided by Claude under Stewart's delegation, 2026-12-17 (BL-147).

## Context

csvkit 2.2.0's csvgrep compiles `-r`/`--regex` with Python's `re.compile` (`csvgrep.py` line 64)
and tests each searched cell with `pattern.search(value)`. The oracle runs CPython 3.14
(ADR-0066). .NET's `Regex` reads most of the same syntax, but not all of it the same way: named
groups are `(?P<name>...)`, `\Z` is .NET's `\z`, `{,n}` is a repeat, possessive repeats exist,
`\w`, `\s` and `\b` follow `str.isalnum()` and `str.isspace()`, `(?a)` and `(?x)` change the
escapes, and a bad pattern raises `re.PatternError` with CPython's own message and position,
which csvkit's handler prints as `PatternError: <message>` and exit 1. The BCL has no Python
regular expression engine, and no package may be added.

## Decision

- `Snip.Csvkit.Csvgrep.PythonRegex` checks and translates the pattern in one pass that follows
  `Lib/re/_parser.py` at v3.14 (`_parse`, `_escape`, `_class_escape`, `_parse_flags`), then
  compiles the result as a .NET `Regex` with `CultureInvariant`. `search` is `IsMatch`.
- Every check `_parser.py` makes while reading is made in its order, with its message and the
  position it reports, and `(line L, column C)` when the pattern has a newline: unterminated and
  unbalanced groups, nothing to repeat, multiple repeat, min greater than max, unterminated
  sets, bad escapes, incomplete hex escapes, octal range, group references (invalid, open,
  unknown names, bad names, redefinitions), conditionals, unknown extensions, inline flags and
  global flags not at the start.
- Translation: every capturing group becomes an explicitly numbered .NET group `(?<n>...)`, so
  `\n`, `(?P=name)` and `(?(name)...)` keep Python's numbering; `\Z` and `\z` become `\z`;
  `{,n}` and `{,}` get a 0 minimum; a `{` that does not close a repeat is a literal; possessive
  `X*+` becomes `(?>X*)`; `\d \s \w \b \B` and their negations become the classes Python's
  `str` (or, under `a`, ASCII) defines; `(?x)` whitespace and comments are dropped by the
  translation, and `a`, `u`, `x` never reach .NET; every literal escape and class member is
  written as `\uXXXX`.
- A pattern only .NET rejects (a repeat count past `Int32.MaxValue`) raises `re.PatternError`
  with .NET's message.
- `-f`'s file is opened straight after parsing (argparse's `FileType('r')`), so a missing file is
  `argument -f/--file: can't open ...` with exit 2, and read as UTF-8, the encoding CPython 3.14
  uses on Linux and macOS, where csvkit is mostly run.

## Known differences, filed as BL-258

`\N{name}` (no Unicode name table in the BCL yet: it reports that snip does not read it); the
fixed-width look-behind check; positions counted in UTF-16 units after an astral character;
astral characters inside a class; `\S` and `\W` inside a class use .NET's definitions; the
`OverflowError` for a repeat count of 2**32-1 or more.

## Consequences

Patterns csvgrep users write match as in csvkit, and bad ones fail with csvkit's bytes. The
translator lives in the csvgrep library because only csvgrep compiles user patterns; a second
tool that needs it moves it to a shared csvkit part library in its own task.
