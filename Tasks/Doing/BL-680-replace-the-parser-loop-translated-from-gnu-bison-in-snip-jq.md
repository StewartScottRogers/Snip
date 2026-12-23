---
id: BL-680
title: Replace the parser loop translated from GNU Bison in Snip.Jq.Parser with our own
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Parser.UnitLibrary, Original/Jq/Snip.Jq.Parser.UnitTests, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-23
completed:
---
# BL-680 — Replace the parser loop translated from GNU Bison in Snip.Jq.Parser with our own

## Goal

`snip json` parses jq programs with a parse loop of Snip's own, and no translation of GNU Bison's skeleton ships in Snip.

## Context

BL-614 found that `JqLalrDriver` (ADR-0097) is a C# translation of Bison 3.8.2's `yacc.c` skeleton, GPL-3.0-or-later with a special exception whose reach over a translation is a legal reading. Stewart decided on 2026-12-23 to replace it (BL-642). jq itself is MIT, so its grammar (`src/parser.y`) and the actions stay usable. Write the new loop from jq's grammar and the published LALR(1) or another textbook method, and from what the pinned jq 1.8.2 does; do not open `JqLalrDriver.cs`, Bison's skeleton or the generated `src/parser.c` while writing it, and note in the ADR what was consulted. Decide whether `JqParserTables`, whose compressed layout and names are Bison's, is replaced too: tables Snip derives itself from the grammar are the clean answer. Behaviour stays: the same trees, the same syntax error texts and positions, error recovery, the depth limit, and no recursion on the program's nesting.

## Acceptance criteria

- [ ] `JqLalrDriver` is gone, and no code in `Snip.Jq.Parser` is translated from Bison's skeleton; an ADR that supersedes ADR-0097 says how the new code was written and from what.
- [ ] The existing parser unit tests pass unchanged, except where they name a removed type.
- [ ] Valid and invalid programs, compared before and after the change over jq's own test programs and at least 1,000 generated ones, give the same trees and the same errors.
- [ ] The jq differential tests give the same results as before the change.
- [ ] `THIRD-PARTY-NOTICES.txt` no longer lists GNU Bison, and its test passes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Jq.Parser.UnitLibrary.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8645d91a 4aca2edc c3a9ea12 5555b1a1 f3899a96 ab675dc1.
