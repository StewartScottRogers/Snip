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
completed:
---
# BL-988 — Read a file named to snip json --stream piece by piece, as it reads a pipe

## Goal

snip json --stream on a named file takes no more memory than on the same bytes piped in, unless jq does too.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.2 on Windows, writing recipes, and compared none of it with the upstream: measure the pinned program first, on current code. Where snip copies the upstream, keep it and say so in the Notes. 6: `snip json -c -n --stream '<filter using inputs>' big.json` on 138 MB peaked at 446 MB, against 53 MB piped. Measured once.

## Acceptance criteria

- [ ] The Notes give the peak memory of jq and snip for a named and a piped large file, and a test fails if a named file is read whole under --stream.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 491cd8c9.
