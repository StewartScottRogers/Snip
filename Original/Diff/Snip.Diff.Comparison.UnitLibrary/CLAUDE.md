# Snip.Diff.Comparison.UnitLibrary

Which lines of two files `snip diff` shows as changed. Part of `snip diff`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- **Never open or read diffutils' source** (GPL-3.0, ADR-0590). A difference from GNU diff is settled by probing the
  pinned binary.
- `LineComparison`: sets aside the common ends, leaves lines out (`LeftOutLines`; none under `-d`), searches (`ShortestEditSearch`), slides
  runs (`RunShifter`). `LineKey` gives what of a line is compared (ADR-0592). ADR-0591 gives each rule; every number in them was measured, so change one only with a differential
  test that shows why.
- `IgnorableLines` marks the changes `-B` and `-I` ignore. `LinePattern` reads GNU's basic regular expressions
  (`GnuPatternTranslator`, `BracketTranslator`) for `-I`, `-F` and `-p` (ADR-0593).
- Time and memory must stay bounded for large, very different files: the search's cost limit does it, except under `-d`,
  which asks for the whole search and so must stop when the run is cancelled. No one match may run without end: linear
  matching, else a time limit for each match, which is not a limit on the run.
