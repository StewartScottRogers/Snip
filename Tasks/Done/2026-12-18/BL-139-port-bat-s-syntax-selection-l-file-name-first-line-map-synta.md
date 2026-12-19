---
id: BL-139
title: Port bat's syntax selection (-l, file name, first line, --map-syntax, --ignored-suffix, --fallback-syntax) into Snip.Bat.Syntax
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-105, BL-106, BL-107, BL-136, BL-137, BL-255, BL-253, BL-254]
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Mapping, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Snip.Bat.Syntax.UnitLibrary.csproj]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-139 — Port bat's syntax selection (-l, file name, first line, --map-syntax, --ignored-suffix, --fallback-syntax) into Snip.Bat.Syntax

## Goal

Snip.Bat.Syntax picks a syntax as bat 0.27.0 does: -l by name or extension, file name, first line, --map-syntax, --ignored-suffix and --fallback-syntax, with bat's message for an unknown -l. This is the last part of BL-108.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 (commit a1a7917e6bdceb8ba0563254b339935df914c9db) may be read and translated, but its bundled syntaxes only after each one's licence is recorded (ADR-0044); Bat.md's "Syntaxes" table records each, with the source repository and the commit v0.27.0 pins. The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning (Get-UpstreamBinaries.ps1). BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). The definitions are read by the existing Definitions/SyntaxDefinitionLoader (SyntaxDefinitionLoader.Load(text, fallbackName) returns a SyntaxDefinition with Name, Scope, FileExtensions, FirstLineMatch, Hidden). Split from BL-108.
Translate src/assets.rs (get_syntax and its helpers), src/syntax_mapping.rs and src/syntax_mapping/builtins (the builtin glob mappings, e.g. *.conf, /etc/*). Use BL-138's catalogue. An unknown -l is '[bat error]: unknown syntax: 'x'', exit 1 (measure the exact bytes). Globs are matched as bat's globset does; if Shared/Snip.Globset fits, use it, else build what is needed here.

## Acceptance criteria

- [x] Syntax selection by -l name and extension, file name, first line, --map-syntax, --ignored-suffix and --fallback-syntax matches bat 0.27.0 on measured cases, and an unknown -l gives its message, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Syntax.UnitLibrary passes every gate.

## Notes

2026-12-18 run: widened touches by Snip.Bat.Syntax.UnitLibrary.csproj (no task in Doing touches it) to reference Shared/Snip.Globset, which fits bat's globset (literal separator, case-insensitive, backslash escapes except where it separates folders, as on Windows); SyntaxMappingRule now compiles through it, so --map-syntax takes classes and alternates and gives globset's own parse errors.
Translated from bat at a1a7917 (the pinned binary's commit): assets.rs get_syntax / get_syntax_for_path / get_syntax_for_file_name / get_syntax_for_file_extension / get_first_line_syntax, syntax_mapping.rs get_syntax_for (custom rules before builtin, verbatim-prefix retry, ignored-suffix retry), ignored_suffixes.rs (15 defaults, an empty --ignored-suffix ignored) and app.rs's --map-syntax parsing (reversed so a later value wins, split at the last colon). New in Selection/Mapping: SyntaxSelector, SyntaxSelectionRequest, SyntaxMapping, IgnoredSuffixes, SyntaxSelectionException, BatPath, GlobErrorText. The pinned bat's --fallback-syntax is used only after path and first line fail (an unknown name is an error only then), and it retries a symlink's resolved path (SyntaxSelectionRequest.ResolvedPath).
Measured on bat 0.27.0 (--color=always, HOME/XDG_CONFIG_HOME unset) by comparing a file's output with its output under -l <name>: every expected name in SyntaxSelectorTests; the errors "[bat error]: unknown syntax: 'xyz'" (prefix always red, exit 1), the invalid-mapping text and globset's four glob-parse texts, pinned in SyntaxMappingTests. Also measured: piped without colour, bat runs selection only for -l (controller.rs), so an unknown --map-syntax or --fallback-syntax name errors only with colour; wiring that is the command's work (Snip.Bat.UnitLibrary), not this library's. Snip.Bat.Syntax.UnitLibrary: 100% line, 100% branch, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: b057ff82 4deda7fa.
- 2026-12-18: Doing -> Done. SyntaxSelector picks bat 0.27.0's syntax by -l, mapping rules, file name, ignored suffixes, first line and fallback, pinned by measured unit tests; Snip.Bat.Syntax at 100% line and branch
