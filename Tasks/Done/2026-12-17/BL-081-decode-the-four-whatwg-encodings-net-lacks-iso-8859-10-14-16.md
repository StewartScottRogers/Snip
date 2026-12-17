---
id: BL-081
title: Decode the four WHATWG encodings .NET lacks (ISO-8859-10, -14, -16, x-user-defined) for snip search -E
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-061]
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Search/EncodingLabels.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Search/SingleByteEncodings, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Search/SingleByteEncodings]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-081 — Decode the four WHATWG encodings .NET lacks (ISO-8859-10, -14, -16, x-user-defined) for snip search -E

## Goal

`snip search -E` accepts every label of ISO-8859-10, ISO-8859-14, ISO-8859-16 and x-user-defined and decodes those files as rg 16.0.0 does.

## Context

BL-061 mapped every WHATWG label to a .NET decoder (`Search/EncodingLabels.cs`, ADR-0037), but .NET (CodePagesEncodingProvider included) has no decoder for these four, so their labels (iso-8859-10, csisolatin6, iso-ir-157, iso8859-10, iso885910, l6, latin6; iso-8859-14, iso8859-14, iso885914; iso-8859-16; x-user-defined) still give `unknown encoding`, while rg 16.0.0 accepts them (measured: `rg -E iso-8859-10` and `rg -E x-user-defined` search normally). Build each as a hand-written single-byte `System.Text.Encoding` from the WHATWG index files (index-iso-8859-10.txt and so on; x-user-defined maps 0x80-0xFF to U+F780-U+F7FF) and add its row to `EncodingLabels`.

## Acceptance criteria

- [x] Each of the four encodings' labels resolves through `SearchEncoding.FromLabel`, and a unit test decodes bytes 0x80-0xFF of each to the code points WHATWG's index gives.
- [x] A unit test measured against rg 16.0.0 searches a file in one of them with `-E`.
- [x] Snip.Ripgrep.Searcher.UnitLibrary still meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- Tables measured from the pinned rg 16.0.0, not typed: a file of bytes 0x80-0xFF one per line, `rg -E <name> -N ''`, gives each byte's code point (redirected through Git Bash; a PowerShell redirect re-encoded the output and lost U+00AD). 0x80-0x9F are the C1 controls in the three ISO encodings; x-user-defined is U+F780 + n. Every one of the twelve labels measured as accepted by rg (`-c` counted all 128 lines).
- `SingleByteEncoding` (a `System.Text.Encoding`, ASCII low half plus a 128-character table) and `WhatwgSingleByteEncodings.Find` in `Search/SingleByteEncodings`; `EncodingLabels` asks it before .NET's code pages, its rows carrying code page 0. Encoding the other way gives `?` for a character outside the table, as .NET's single-byte encodings do by default. Recorded in ADR-0080.
- Measured searches pinned in `SingleByteEncodingSearchTests` (iso-8859-16, iso-8859-14, x-user-defined). `snip search` still answers not yet ported, so the check is at the searcher library.
- Measure-CodeQuality: Snip.Ripgrep.Searcher.UnitLibrary 100% line, 100% branch, 0 failing members. Fast tests green, format clean. Tests are byte-level, no file system or platform dependence.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 14d1a451 0d328ac5 431fc4cf.
- 2026-12-17: Doing -> Done. snip search's searcher decodes ISO-8859-10, -14, -16 and x-user-defined under all their WHATWG labels, as rg 16.0.0 does
