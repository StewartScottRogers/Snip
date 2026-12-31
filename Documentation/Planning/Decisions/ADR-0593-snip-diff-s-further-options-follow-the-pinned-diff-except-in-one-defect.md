# ADR-0593 — `snip diff`'s further options follow the pinned diff, except in one defect and in how `-t` counts wide characters

- **Status:** Accepted
- **Date:** 2026-12-30
- **Decided by:** Claude under Stewart's delegation

## Context

BL-1032 adds to `snip diff` the context format, the editor scripts, `-B`, `-I`, `-p`, `-F`, `-t`, `-T`, `-d`, `-S`,
`--from-file`, `--to-file`, `--ignore-file-name-case` and the smaller options beside them. diffutils' source is never opened
(ADR-0590), so each rule comes from GNU diff's manual and help and from running the pinned binaries on Windows and Linux.

## What was measured

- A context header dates a file as C's `asctime` does in the C and POSIX locales (`LC_ALL`, else `LC_TIME`, else `LANG`) and as
  a unified header does in any other.
- Lengths of context: diff shows the longest of those given; digits (`-5`) stand alone unless a length was given in full.
  `--context=` and `--unified=` with nothing after mean 0 (`snip diff` showed 3 for `--unified=` until now).
- `-p` alone asks for the context format; `-F` alone does not. A heading is the last matching line before the hunk, without
  leading and trailing white space, cut to 40 bytes.
- A run is ignorable when each of its lines is empty (`-B`) or matches an `-I` expression. An ignorable run joins the run before
  it when fewer lines than the context lie between them; a hunk of ignorable runs alone is not shown.
- The lines two files begin and end with are set aside by their bytes, whatever `-i` or `-w` ignores. `-e` and `-f` take a last
  line without a newline to be the same as one with it, and end with exit code 2 saying so of each such file.
- The Windows build reads text, so `-e -q` and `-f -q` compare lines there and complain; with `--binary`, and on Linux, they
  compare bytes.
- `-t` counts a backspace as one back, a CR as a return to the start after which the mark is written again (not in the unified
  format), and a control character as nothing. In the C locale a byte is a column, except 0x80 to 0x9F in the Windows build.
- The expressions of `-I` and `-F` are grep's basic ones; the refusals are worded as the binary words them.

## Choices

- **One defect is not copied.** With `--from-file` or `--to-file` naming a directory and several operands, diff 3.12 compares the
  first and then says the directory is not there, on Windows and Linux. `snip diff` compares every operand with it.
- An expression is matched by .NET's engine that does not backtrack, which takes time linear in the line. One with a back
  reference, `\<` or `\>` needs backtracking; a match that takes more than 5 seconds ends the run with exit code 2. A pattern
  longer than 10,000 characters or nested deeper than 200 is refused as too big.
- In a UTF-8 locale `-t` gives East Asian wide characters and emoji two columns and combining marks none, from a short table: the
  two builds carry their own tables, and .NET has none.
- `-l` (it starts `pr`), `-y`, `--color`, the group and line formats and `-D`, `--no-dereference` and `--speed-large-files` stay
  unported and end with exit code 2. *Superseded:* ADR-0594 ported `-y` and ADR-0595 `--color`, the group and line formats
  and `-D`.

## Consequences

Good: scripts that patch, ignore blank or matching lines, or compare many files with one work as with GNU diff. Bad: a
character outside the short table may be counted otherwise under `-t`.
