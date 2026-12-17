# ADR-0105: jq's writer writes LF, leaves text mode to the wiring and keeps its own stack

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-211)

## Context

`Snip.Jq.Json` (ADR-0081) needs jq-1.8.2's JSON writer: pretty (`--indent 0`-`7`, `--tab`,
`--indent -1`), `-c`, `-a`, `-S`, `-r`, `-j`, `--raw-output0`, `--seq` and `-C` with `JQ_COLORS`.
Every byte was measured with the pinned jq-1.8.2 Windows binary before a unit test pinned it. Two
measured facts shape the design: the Windows build writes CR LF for every LF (also inside a raw
string) unless `-b` is given, while Linux and macOS write LF; and jq writes values nested up to
10,000 levels deep (deeper ones as `<skipped: too deep>`), which a recursive C# writer cannot do
on a 1 MB thread stack (measured: the test host crashed with a stack overflow).

## Decision

- **The writer gives jq's own text, with LF.** `JqValueDumper` (`jv_dump_term`) and
  `JqResultWriter` (the output step of `main.c`'s `process`) give the text jq means to write.
  `JqTextModeOutput` is what the Windows build's text-mode standard output does to it (LF becomes
  CR LF); the wiring applies it on Windows unless `-b`, as it applies `JqTextModeInput` to input.
  Both platforms' answers are pinned by unit tests that run on every platform.
- **No recursion.** `JqValueDumper` keeps its own stack of pieces still to write, so a value
  10,000 levels deep is written as jq writes it on any thread.
- **Numbers from the BCL.** A computed double takes .NET's shortest round-trip digits ("R") laid
  out by the measured rule (exponent form when the point falls 4 or more places before the digits
  or more than 15 past them, a signed exponent of at least two digits); jq's bundled `dtoa.c` is
  not translated (`Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md`).
- **`JQ_COLORS`** is read as measured: fields of digits and `;` of any length, empty fields
  allowed, extra fields ignored; any other character keeps every default and the wiring writes
  `Failed to set $JQ_COLORS`.

## Consequences

The jq command's wiring composes the writer, the text-mode translation and the `-b` choice, and
writes `jq: error (at <location>): ` + `JqResultWriter.NulWithRawOutput0Message` and exits 5 when
`TryFormat` refuses a string holding NUL under `--raw-output0`.
