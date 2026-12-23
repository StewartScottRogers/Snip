---
id: BL-680
title: Replace the parser loop translated from GNU Bison in Snip.Jq.Parser with our own
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Parser.UnitLibrary, Original/Jq/Snip.Jq.Parser.UnitTests, THIRD-PARTY-NOTICES.txt, Documentation/Planning/Decisions/ADR-0272-jq-programs-are-parsed-by-snips-own-loop-over-tables-derived-from-jqs-grammar.md, Documentation/Planning/Decisions/ADR-0097-jq-parser-runs-jqs-own-bison-tables.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-680 — Replace the parser loop translated from GNU Bison in Snip.Jq.Parser with our own

## Goal

`snip json` parses jq programs with a parse loop of Snip's own, and no translation of GNU Bison's skeleton ships in Snip.

## Context

BL-614 found that `JqLalrDriver` (ADR-0097) is a C# translation of Bison 3.8.2's `yacc.c` skeleton, GPL-3.0-or-later with a special exception whose reach over a translation is a legal reading. Stewart decided on 2026-12-23 to replace it (BL-642). jq itself is MIT, so its grammar (`src/parser.y`) and the actions stay usable. Write the new loop from jq's grammar and the published LALR(1) or another textbook method, and from what the pinned jq 1.8.2 does; do not open `JqLalrDriver.cs`, Bison's skeleton or the generated `src/parser.c` while writing it, and note in the ADR what was consulted. Decide whether `JqParserTables`, whose compressed layout and names are Bison's, is replaced too: tables Snip derives itself from the grammar are the clean answer. Behaviour stays: the same trees, the same syntax error texts and positions, error recovery, the depth limit, and no recursion on the program's nesting.

## Acceptance criteria

- [x] `JqLalrDriver` is gone, and no code in `Snip.Jq.Parser` is translated from Bison's skeleton; an ADR that supersedes ADR-0097 says how the new code was written and from what.
- [x] The existing parser unit tests pass unchanged, except where they name a removed type.
- [x] Valid and invalid programs, compared before and after the change over jq's own test programs and at least 1,000 generated ones, give the same trees and the same errors.
- [x] The jq differential tests give the same results as before the change.
- [x] `THIRD-PARTY-NOTICES.txt` no longer lists GNU Bison, and its test passes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Jq.Parser.UnitLibrary.

## Notes

- `touches` widened to ADR-0272, ADR-0097 and the ADR index: the first criterion asks for the ADR.
- The tables are Snip's own too, derived from jq's grammar by the parser's unit tests; ADR-0272 holds the evidence.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8645d91a 4aca2edc c3a9ea12 5555b1a1 f3899a96 ab675dc1.
- 2026-12-23: Doing -> Done. snip json parses with Snip's own loop over tables derived from jq's grammar; trees and errors match the old parser on 64,958 programs.
- 2026-12-23: Correction: the old and new parsers were compared on 80,958 programs, as ADR-0272 lists, not 64,958.
