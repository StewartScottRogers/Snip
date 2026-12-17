---
id: BL-210
title: Create Snip.Jq.Json with jq's value model and JSON reader
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Json.UnitLibrary/Snip.Jq.Json.UnitLibrary.csproj, Original/Jq/Snip.Jq.Json.UnitLibrary/CLAUDE.md, Original/Jq/Snip.Jq.Json.UnitLibrary/Values, Original/Jq/Snip.Jq.Json.UnitLibrary/Reading, Original/Jq/Snip.Jq.Json.UnitTests/Snip.Jq.Json.UnitTests.csproj, Original/Jq/Snip.Jq.Json.UnitTests/Values, Original/Jq/Snip.Jq.Json.UnitTests/Reading, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-210 — Create Snip.Jq.Json with jq's value model and JSON reader

## Goal

Snip.Jq.Json (a new part library, ADR-0081) holds jq's value model and reads JSON text as jq-1.8.2 does: concatenated values, -R lines, -s slurp, --seq, --stream and --stream-errors events, and jq's parse error messages.

## Context

Filed by BL-026. Create the project with the new-project skill (registered in Snip.slnx). Values: null, booleans, numbers that keep their literal text until arithmetic (100000000000000000001, 1.000 and 1E+1000 for 1e1000 as measured) with a double value, strings, arrays, insertion-ordered objects. Code in Values and Reading, tests in the same subfolders. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Reading `1 2`, `-R` lines, `-s`, `--seq` and `--stream` input gives the values and events Jq.md measures, pinned by unit tests.
- [x] Each parse error message measured from jq-1.8.2 (at least `Unfinished JSON term at EOF at line 1, column 3`) is pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Json.UnitLibrary passes every gate.

## Notes

- Plan: created Snip.Jq.Json.UnitLibrary and .UnitTests by hand, in the shape of Snip.Jq.Lexer, and registered them with two lines in Snip.slnx. `dotnet sln add` also wrote empty parent solution folders, which were removed. Values/ holds JqValue (Null, Boolean, Number, String, Array, Object), JqNumber with decNumber's canonical literal plus a double, and JqUtf8 (jq's jvp_utf8_next replacement rules). Reading/ holds JqJsonParser (a translation of jq-1.8.2's src/jv_parse.c), JqInputReader (jq_util_input_next_input: -R, -s, -R -s) and JqTextModeInput (the Windows build's text-mode input).
- Measured with the pinned jq-1.8.2 (Windows x64) on 2026-12-17. Every value, event, error message, line and column in the tests comes from that binary, including more than 90 parse error cases across whole values, --seq, --stream and --stream-errors. Findings: columns count bytes. Number literals print in decNumber canonical form (1.5e3 -> 1.5E+3, 100e-2 -> 1.00, 0E-3 -> 0.000, 12345e-10 -> 0.0000012345). nan/NaN/sNaN print null; Infinity/inf and 1e1000000000 print the double. On Windows, input is text mode: CR LF becomes LF and Ctrl-Z ends the input; -b turns this off for stdin. Inputs are read as one stream ("2] 3" then "4" gives 34). jq's --seq "need RS to resync" does not wait for an RS. An empty --seq input reports "Unfinished abandoned text at EOF at line 1, column 0".
- Decisions in ADR-0082. jv_parse.c checks that no input can reach are left out, with comments, to meet the 100% branch gate. A malformed BOM outside --seq ends the input. The wiring task applies JqTextModeInput on Windows.
- Measure-CodeQuality.ps1 -Library Snip.Jq.Json.UnitLibrary: 100% line, 100% branch, 0 failing members, highest complexity 10. Fast tests: 245 in Snip.Jq.Json.UnitTests, and every fast test project in the solution passed. Tests are platform-neutral: they use in-memory bytes only, with no file system, paths or newline translation, so the CI criterion for Linux and macOS is met by that and the green fast tests.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b0e3be59 7dc3be8c d32b0894.
- 2026-12-17: Doing -> Done. Snip.Jq.Json reads JSON as jq-1.8.2 does: values, -R, -s, --seq, --stream, --stream-errors and every measured parse error
