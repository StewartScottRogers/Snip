---
id: BL-732
title: Decide which control characters snip disk, data, list and fuzzy keep from the terminal
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-308, BL-709, BL-588]
touches: [Documentation/Planning/Decisions/README.md, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Miller.md, Documentation/Product/Upstreams/Eza.md, Documentation/Product/Upstreams/Fzf.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfFilterAnsiEscapesTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-732 — Decide which control characters snip disk, data, list and fuzzy keep from the terminal

## Goal

One ADR decides, for `snip disk`, `snip data`, `snip list` and `snip fuzzy --ansi`, which control characters in names and data reach a terminal as the upstream sends them and which are made harmless there.

## Context

Found by BL-308 (ADR-0294). gdu 6.0.0 writes a name as it is, and snip matches it byte for byte: a name holding `ESC]0;title BEL`, SGR escapes, a line break, a carriage return, a C1 control (U+009B) or a bidirectional override (U+202E) reaches the terminal raw, with and without `-c`. So whoever can create a file in a scanned directory can forge lines, recolour the screen or set the window's title. ADR-0002 asks for the upstream's bytes; output to a pipe must stay as it is whatever is decided. Names in the `gdu: cannot ...` lines on standard error are part of the question.

BL-735, BL-797 and BL-895 asked the same question for the other commands and were merged into this task on 2026-12-24 (BL-928). Their files are in `Done` and hold each measurement in full; in short:
- `snip data` (BL-735, from BL-709), like mlr 6.24.0: C1 controls written as UTF-8 (U+009B is CSI, U+009D is OSC) in names and values of every format; every control character in NIDX values; `print`, `eprint`, and `tee`, `emit` and `print` redirected to the terminal; comments passed by `--pass-comments`; error messages that quote data or arguments. BL-709 advised to differ for C1, NIDX and error messages, at a terminal only, and to stay with mlr for `print` and redirects. BL-640 would let raw C1 bytes through too.
- `snip list` (BL-797, from BL-591, ADR-0334), like eza 0.23.5: C1 controls in names, link targets and headings, and extended attribute names under `-l@`, ESC included. eza is EUPL-1.2: measure the binary, never read its source.
- `snip fuzzy --ansi` (BL-895, from BL-714), like fzf 0.76.0: an ESC at the end of a line, which `--accept-nth` can join to another field into a live sequence; an ESC before a line feed under `--read0`; C1 controls; BEL and other controls outside a sequence.

## Acceptance criteria

- [x] An ADR states the decision for each case above and in BL-735, BL-797 and BL-895, what it covers and why, with the same answer for every command unless it gives a reason.
- [x] `Gdu.md`, `Miller.md`, `Eza.md` and `Fzf.md` under `Documentation/Product/Upstreams` state the resulting behaviour, and each difference chosen is a line in `KnownDifferences.txt`.
- [x] For each command, unit tests pin what is printed for the cases the ADR names, or a task on the board does that together with the change the ADR chose.

## Notes

- ADR-0415 decides it. By rule: names (gdu, eza), names and values and passed comments (mlr) and quoted text in messages are shown as text at a terminal; the lines of `snip fuzzy`, and what a `snip data` program prints, stay the upstream's. Bidirectional characters stay.
- No behaviour changes here. Built by, with the unit tests: BL-940 (disk), BL-941 (data), BL-942 (list). `snip fuzzy` keeps fzf's bytes, measured again with fzf 0.76.0 and pinned in `FzfFilterAnsiEscapesTests`; `touches` widened for that file, which no task in Doing names.
- Found beside it, a security matter by ADR-0395: `snip search` and `snip duplicates` write names raw as well: BL-943, BL-944. Not measured at a terminal, only read in the code.
- BL-640 and BL-744 now say what holds for raw bytes 80 to 9F.
- The lines in `KnownDifferences.txt` say that snip still behaves as the upstream until each task lands.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 62c2665d bc5a26e7 30611659.
- 2026-12-24: Doing -> Done. ADR-0415 decides it for every command; BL-940 to BL-942 build it for disk, data and list, and unit tests pin what snip fuzzy keeps.
