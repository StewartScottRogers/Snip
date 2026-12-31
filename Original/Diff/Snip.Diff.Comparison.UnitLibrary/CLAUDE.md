# Snip.Diff.Comparison.UnitLibrary

Which lines of two files `snip diff` shows as changed. Part of `snip diff`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- **Never open or read diffutils' source** (GPL-3.0, ADR-0590). A difference from GNU diff is settled by probing the
  pinned binary.
- `LineComparison`: sets aside the common ends, leaves lines out (`LeftOutLines`), searches (`ShortestEditSearch`), slides
  runs (`RunShifter`). `LineKey` gives what of a line is compared (ADR-0592). ADR-0591 gives each rule; every number in them was measured, so change one only with a differential
  test that shows why.
- Time and memory must stay bounded for large, very different files: the search's cost limit does it.
