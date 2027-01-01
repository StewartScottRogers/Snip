# ADR-0594 — `snip diff`'s side by side columns follow the pinned diff, up to a width of a million columns

- **Status:** Accepted
- **Date:** 2026-12-30
- **Decided by:** Claude under Stewart's delegation

## Context

BL-1033 adds `-y`, `-W`, `--left-column` and `--suppress-common-lines` to `snip diff`. diffutils' source is never opened
(ADR-0590), so each rule below comes from running the pinned binary on made-up and random files.

## What was measured

- With `t` the tab size (1 under `-t`) and `w` the width (130), the right column starts at `(w + t + 3) / 2`, rounded down to
  a multiple of `t`. The left column's width is the smaller of that less 3 and `w` less that, at least 0; when it is 0 the
  right column starts at `w`. The mark is halfway between the left column's end and the right column's start, less a half.
- Blank space is written as tabs while a tab stop is not passed, then spaces; under `-t` as spaces. Nothing is written before
  an empty right line.
- Marks: space, `|`, `<`, `>`, `\` and `/` (only one of a changed pair ends with a newline), `(` and `)`. A line of the output
  ends with a newline when either line it shows does.
- Changes `-B` and `-I` ignore are written as common lines, paired by position; lines one side has more of are marked `(` or
  `)`, and `--left-column` leaves the `)` ones out.
- Files that are the same are written too, and headed by their command line in a directory, unless
  `--suppress-common-lines` is given. `-q` writes nothing of them.
- In a column of width `n`: a character is written while it ends within `n`; a tab only when it stops short of `n`, or under
  `-t` as spaces up to `n`; a CR returns to the column's start; a backspace goes back one while the column is within `n`,
  writing spaces instead where something was left out. A form feed or vertical tab is written without counting as written,
  so the blank after it can start with a tab.
- A byte that is not UTF-8 takes one column in a UTF-8 locale; `-t` gave it none until now.

## Choices

- **A width over 1,000,000 is refused** with `-y`, exit code 2. diff takes any width and then writes blanks for as long as
  it is let, and the .NET API and the MCP server hold their output in memory.
- Under `-E`, a `--tabsize` over 64 compares a run of spaces by its length, so that a huge tab size takes no memory.

## Consequences

Good: the columns are diff's, byte for byte, in every case the differential tests and some thousands of random pairs tried.
Bad: the rules are fitted, so an input unlike those tried could be cut otherwise.
