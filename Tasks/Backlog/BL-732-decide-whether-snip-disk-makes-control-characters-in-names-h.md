---
id: BL-732
title: Decide whether snip disk makes control characters in names harmless at a terminal
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-308]
touches: [Documentation/Planning/Decisions/README.md, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-23
completed:
---
# BL-732 — Decide whether snip disk makes control characters in names harmless at a terminal

## Goal

An ADR decides whether `snip disk` writes control characters in a file's name to a terminal unchanged, as gdu does, or makes them harmless there.

## Context

Found by BL-308 (ADR-0294). gdu 6.0.0 writes a name as it is, and snip matches it byte for byte: a name holding `ESC]0;title BEL`, SGR escapes, a line break, a carriage return, a C1 control (U+009B) or a bidirectional override (U+202E) reaches the terminal raw, with and without `-c`. So whoever can create a file in a scanned directory can forge lines, recolour the screen or set the window's title. ADR-0002 asks for the upstream's bytes; output to a pipe must stay as it is whatever is decided. Names in the `gdu: cannot ...` lines on standard error are part of the question.

## Acceptance criteria

- [ ] An ADR states the decision, what it covers (listing, link targets, error lines) and why, and `Gdu.md` states the resulting behaviour.
- [ ] If the decision differs from gdu, a task to implement it is on the board.

## Notes

## Log

- 2026-12-23: Created.
