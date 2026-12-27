---
id: BL-989
title: Read PYTHONIOENCODING with an error handler, or empty, in snip csv as Python does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit, Conformance/Csvkit]
requirement: none
created: 2026-12-27
completed:
---
# BL-989 — Read PYTHONIOENCODING with an error handler, or empty, in snip csv as Python does

## Goal

snip csv takes PYTHONIOENCODING as csvkit under Python does.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.4 on Windows x64. Measure the pinned program first; where snip copies the upstream, keep it and say so in the Notes. `PYTHONIOENCODING=utf-8:surrogateescape snip csv csvstack a.csv` stops with `LookupError: unknown encoding: utf-8:surrogateescape`, and the variable set but empty with `LookupError: unknown encoding: `. Python takes `encoding:errors` and treats an empty value as unset. csvkit has no release binary: use its container (Sandbox/upstream-containers).

## Acceptance criteria

- [ ] The Notes give what csvkit does for both forms and for an unknown encoding and handler, a test covers each, and snip matches.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 939f5219.
