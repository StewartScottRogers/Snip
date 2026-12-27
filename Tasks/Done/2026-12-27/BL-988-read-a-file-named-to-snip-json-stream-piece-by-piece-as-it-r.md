---
id: BL-988
title: Read a file named to snip json --stream piece by piece, as it reads a pipe
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq, Conformance/Jq]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-988 — Read a file named to snip json --stream piece by piece, as it reads a pipe

## Goal

snip json --stream on a named file takes no more memory than on the same bytes piped in, unless jq does too.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.2 on Windows, writing recipes, and compared none of it with the upstream: measure the pinned program first, on current code. Where snip copies the upstream, keep it and say so in the Notes. 6: `snip json -c -n --stream '<filter using inputs>' big.json` on 138 MB peaked at 446 MB, against 53 MB piped. Measured once.

## Acceptance criteria

- [x] The Notes give the peak memory of jq and snip for a named and a piped large file, and a test fails if a named file is read whole under --stream.

## Notes

Measured on Windows against jq 1.8.2 with `-c -n --stream 'reduce inputs as $x (0; . + 1)'`, peak working set polled every 20 ms,
on 1,500,000 objects (about 123 MB), once each. "Lines" has one object a line; "one line" is minified.

| Input | jq named | jq piped | snip named before | snip piped before | snip named after | snip piped after |
|---|---|---|---|---|---|---|
| lines | 6 MB | 6 MB | 408 MB | 54 MB | 54 MB | 54 MB |
| one line | 6 MB | 6 MB | 404 MB | 881 MB | 54 MB | 54 MB |

- jq streams a named file, so there was nothing to copy. A named file was read whole (and copied again in text mode on Windows);
  a pipe was held a line at a time, so a minified pipe was held whole too. Both now come in jq's own pieces.
- jq's pieces, measured by where `input_line_number` changes: a line, or 4091 bytes and the rest of a UTF-8 character cut there.
  This also fixes a difference: a value early in a longer line is on the line before the one snip gave.
- A named file another program is writing is now opened, as jq opens it; before it was refused as `Permission denied`.
- A read that fails part way is reported as `jq: error: <reason>` and ends with exit code 2, after the values already read.
  Its wording against jq's was not measured: no way to make a real read fail was set up.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 491cd8c9.
- 2026-12-27: Doing -> Done. snip json reads named files and pipes in jq's pieces; --stream peaks at 54 MB for 123 MB of input, named or piped.
