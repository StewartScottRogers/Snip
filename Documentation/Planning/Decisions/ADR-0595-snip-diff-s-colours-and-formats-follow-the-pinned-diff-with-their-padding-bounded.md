# ADR-0595 — `snip diff`'s colours and formats follow the pinned diff, with their padding, nesting and palette bounded

- **Status:** Accepted
- **Date:** 2026-12-30
- **Decided by:** Claude under Stewart's delegation

## Context

BL-1034 adds `--color`, `--palette`, `-D` and the `--GTYPE-group-format` and `--LTYPE-line-format` options to `snip diff`.
diffutils' source is never opened (ADR-0590), so each rule comes from GNU diff's manual and from running the pinned binaries
on Windows and Linux (with a pseudo-terminal for `--color=auto`).

## What was measured

- `auto`, which `--color` alone means, colours a terminal unless `TERM` is `dumb`. `NO_COLOR` and `DIFF_COLORS` change nothing.
- Lines are coloured before their newline; side by side after it. In the context format every line of a hunk's two sections is
  coloured, unchanged ones too. `-e`, `-f`, `-n`, `-q` and the formats write no colour.
- `--palette` is read as `LS_COLORS` is, with the names `lc rc ec rs hd ad de ln`; `^?` is DEL and the `?` is then read again.
  A palette that cannot be read is complained of when the first difference is about to be written, which is left uncoloured;
  later ones are coloured with what was read.
- `-D` is all four group formats. A group format not given is the changed one's; a changed one not given is the old and then the
  new. A line format not given is `%l` and a newline.
- A `%` that begins nothing known is written as it is. A width or precision past `INT_MAX` writes nothing on Linux; the
  Windows build writes some two thousand million blanks or noughts for one. `snip diff` writes nothing on both.
- A change `-B` or `-I` ignores is part of the unchanged group around it, which shows the first file's lines.
- These options refuse two directories. A file compared with itself is written whole by them and by `-y`.

## Choices

- **Formats and palettes are hostile input.** The conversions of one format may pad to at most 1,000,000 columns, conditions may
  stand 100 deep, and a palette given with `--color` other than `never` may be 4096 characters; past each, exit code 2. Where the output is held in
  memory (the .NET API and the MCP server), a run may pad to at most 100,000,000 columns in all. A format is parsed once, without
  backtracking, and written a part at a time, so the MCP server's output limit and cancellation stop it.
- `TERM` is read only for `auto`, and a host that is not the console is never a terminal, so through the .NET API and the MCP
  server colour comes from the arguments alone (ADR-0440).
- The pinned Windows build takes quotes out of its command line, so formats that hold quotes are compared on Linux only.
- The Windows build has no terminal a test can give it, so `auto` follows what was measured on Linux there too.

## Consequences

Good: merged `#ifdef` files and custom formats work as with GNU diff, in every case the differential tests and 2,500 random
formats and palettes tried. Bad: a format that pads further than the bounds is refused.
