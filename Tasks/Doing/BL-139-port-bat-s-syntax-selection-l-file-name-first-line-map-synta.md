---
id: BL-139
title: Port bat's syntax selection (-l, file name, first line, --map-syntax, --ignored-suffix, --fallback-syntax) into Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107, BL-136, BL-137, BL-255, BL-253, BL-254]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Mapping]
requirement: none
created: 2026-12-17
completed:
---
# BL-139 — Port bat's syntax selection (-l, file name, first line, --map-syntax, --ignored-suffix, --fallback-syntax) into Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax picks a syntax as bat 0.27.0 does: -l by name or extension, file name, first line, --map-syntax, --ignored-suffix and --fallback-syntax, with bat's message for an unknown -l. This is the last part of BL-108.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 (commit a1a7917e6bdceb8ba0563254b339935df914c9db) may be read and translated, but its bundled syntaxes only after each one's licence is recorded (ADR-0044); Bat.md's "Syntaxes" table records each, with the source repository and the commit v0.27.0 pins. The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning (Get-UpstreamBinaries.ps1). BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). The definitions are read by the existing Definitions/SyntaxDefinitionLoader (SyntaxDefinitionLoader.Load(text, fallbackName) returns a SyntaxDefinition with Name, Scope, FileExtensions, FirstLineMatch, Hidden). Split from BL-108.
Translate src/assets.rs (get_syntax and its helpers), src/syntax_mapping.rs and src/syntax_mapping/builtins (the builtin glob mappings, e.g. *.conf, /etc/*). Use BL-138's catalogue. An unknown -l is '[bat error]: unknown syntax: 'x'', exit 1 (measure the exact bytes). Globs are matched as bat's globset does; if Shared/Snip.Globset fits, use it, else build what is needed here.

## Acceptance criteria

- [ ] Syntax selection by -l name and extension, file name, first line, --map-syntax, --ignored-suffix and --fallback-syntax matches bat 0.27.0 on measured cases, and an unknown -l gives its message, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: b057ff82 4deda7fa.
