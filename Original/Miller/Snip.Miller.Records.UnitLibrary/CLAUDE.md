# Snip.Miller.Records.UnitLibrary

What every Miller part passes around (ADR-0075): Miller's typed value (`MillerValue`) with
inference from text and Miller's number output, the ordered map (`MillerMap`) that is both a
record and a map value, and the record-transformer contract a verb implements
(`IRecordTransformer`, `IRecordSink`, `RecordContext`). Part of the Miller port behind
`snip data`.

- References no other Miller part and no other project: every other Miller part references this
  one.
- Inference and output are measured from the pinned mlr 6.24.0; each rule's test names the
  measured answer. A number read from text prints back exactly as read; a computed number
  prints as Miller formats it (`MillerNumberFormatter`).
- `MillerValue.OutputText` follows the run's `--ofmt` for floats, wherever mlr calls `String()`; `OriginalText` is `OriginalString()`. The format is
  the run's `MillerFloatOutputFormat` (ADR-0341), so never keep a text of `OutputText` where another run could read it.
- A value's text (Go's `String()`) is `MillerValueString`: `Of` for output, `KeyOf` to group or compare by, whose length
  stays in line with the value's size (ADR-0265). Walk a nested value with the open collections on the heap: a stack
  overflow cannot be caught.
- Texts that join several values can be too long for a .NET string though each value's is not: count with `MillerJoinedText` and `MillerValueString.LengthOf`, and refuse, before making any of them.
- The JSON text of a map or an array has the run's `MillerRunColours` (ADR-0349), also as a grouping key. Code that writes such a text itself adds them.
- Make an error whose reason is known with `MillerError`, in mlr's wording and measured. `MillerValue.Error` has no reason: use it only where the reason
  is not ported yet, never with one of your own (ADR-0374). Reasons exist only in a run with `-x` (`MillerErrorReasons`).
- A byte that is not UTF-8 is a lone surrogate in every text (ADR-0420). Turn bytes into text and back only with `MillerTextEncoding`, and order texts as Go does with its
  `CompareBytes`.
- `GoSliceSort` is Go's `sort.Slice`: use it wherever mlr calls that, since ties and NaNs end where only it puts them (ADR-0288).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
