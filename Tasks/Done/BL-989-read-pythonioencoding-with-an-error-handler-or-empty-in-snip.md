---
id: BL-989
title: Read PYTHONIOENCODING with an error handler, or empty, in snip csv as Python does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit, Conformance/Csvkit, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Csvkit.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-989 — Read PYTHONIOENCODING with an error handler, or empty, in snip csv as Python does

## Goal

snip csv takes PYTHONIOENCODING as csvkit under Python does.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.4 on Windows x64. Measure the pinned program first; where snip copies the upstream, keep it and say so in the Notes. `PYTHONIOENCODING=utf-8:surrogateescape snip csv csvstack a.csv` stops with `LookupError: unknown encoding: utf-8:surrogateescape`, and the variable set but empty with `LookupError: unknown encoding: `. Python takes `encoding:errors` and treats an empty value as unset. csvkit has no release binary: use its container (Sandbox/upstream-containers).

## Acceptance criteria

- [x] The Notes give what csvkit does for both forms and for an unknown encoding and handler, a test covers each, and snip matches.

## Notes

Measured with csvkit 2.2.0 under CPython 3.14.11 in the container (ADR-0527):

- `utf-8:surrogateescape` and empty: **csvkit fails too**, with the two messages reported, for a file or standard input;
  `-e` overrides. snip already copied this for a file and keeps it. It did not for standard input, which it now does.
- Unknown handler (`utf-8:bogus`, `:replace`): the same `LookupError: unknown encoding: <whole value>`. snip matches.
- `utf-8:` (empty handler) reads as `utf-8`; snip now matches.
- Unknown encoding (`bogus`, `bogus:strict`): Python cannot start, for every tool and `-V`. snip now exits 1 with
  `LookupError: unknown encoding: bogus`, the only line of Python's fatal error it can match.

Not ported, noted in `KnownDifferences.txt`: the value's effect on the encoding of what is written.
Filed BL-992: standard input is not decoded with `-e`.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 939f5219.
- 2026-12-27: Doing -> Done. snip csv takes PYTHONIOENCODING as csvkit under Python does, for files and standard input.
