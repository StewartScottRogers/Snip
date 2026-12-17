---
id: BL-106
title: Port the Sublime syntax definition reader into Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Definitions, Original/Bat/Snip.Bat.Syntax.UnitTests/Definitions]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-106 — Port the Sublime syntax definition reader into Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax reads a .sublime-syntax file (the YAML subset those files use) into a syntax definition model: name, file extensions, first_line_match, variables, contexts with match, scope, captures, push, pop, set, embed, include and meta_* keys.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate the parsing side of syntect (MIT, src/parsing/yaml_load.rs), bat's highlighting dependency. Write the YAML subset reader by hand (no YAML package). Translate Oniguruma constructs .NET regex lacks or reads differently (\\h, \\z, possessive quantifiers, \\p{...} names) into System.Text.RegularExpressions, compiled lazily. Tests use small definitions written for the tests, not bat's bundled ones (their licences are recorded by BL-105). Code in Definitions, tests in Definitions.

## Acceptance criteria

- [x] A test definition using every key above loads into the model, and a malformed one fails with a message naming the line, pinned by unit tests.
- [x] Each Oniguruma construct the reader translates has a unit test showing the .NET pattern matches the same text.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: fd2553c7 5f521ba9 4deda7fa.
- 2026-12-17: Doing -> Done. Snip.Bat.Syntax reads .sublime-syntax files into syntect's model and translates Oniguruma patterns to .NET
