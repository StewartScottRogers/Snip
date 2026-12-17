---
id: BL-037
title: Match an unclosed character class literally in GitignoreGlob
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-002]
touches: [Shared/Globset/Snip.Globset.UnitLibrary/GitignoreGlob.cs, Shared/Globset/Snip.Globset.UnitLibrary/GlobCompiler.cs, Shared/Globset/Snip.Globset.UnitLibrary/GlobOptions.cs, Shared/Globset/Snip.Globset.UnitTests/GitignoreGlobTests.cs]
requirement: none
created: 2026-12-16
completed:
---
# BL-037 — Match an unclosed character class literally in GitignoreGlob

## Goal

An ignore-file line with an unclosed `[` matches that text literally, as ripgrep does, instead of being an error.

## Context

Found in BL-003 on ripgrep 15.1.0 (provisional, as ADR-0009 says): in `.ignore` the lines `a[`, `[]a` and `[!b` each
ignore the file of that exact name and print nothing. `rg -g 'a['` still fails with "unclosed character class;
missing ']'", so `Glob.Parse` must keep its error by default. `GitignoreGlob.Parse` throws `UnclosedClass` today,
so Snip.Ignore reports an `IgnoreFileError` and drops the line.

## Acceptance criteria

- [ ] `GitignoreGlob.Parse` accepts `a[`, `[]a` and `[!b`, and each matches the file of that name.
- [ ] `Glob.Parse` with its default options still throws `UnclosedClass` for them.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Globset.UnitLibrary.

## Notes



## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 2115a9f6 fe691e4c c83c5726.
