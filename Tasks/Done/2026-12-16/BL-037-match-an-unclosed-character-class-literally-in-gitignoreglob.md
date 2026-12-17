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
completed: 2026-12-16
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

- [x] `GitignoreGlob.Parse` accepts `a[`, `[]a` and `[!b`, and each matches the file of that name.
- [x] `Glob.Parse` with its default options still throws `UnclosedClass` for them.
- [x] Measure-CodeQuality.ps1 passes for Snip.Globset.UnitLibrary.

## Notes

- `GlobOptions.UnclosedClassIsLiteral` (off by default) is set by `GitignoreGlob.Parse`; decision in ADR-0012.
- Measured with `rg --files --ignore-file` on ripgrep 15.1.0, the only one on the machine; BL-035 re-measures
  `GitignoreGlobTests` on 16.0.0. Only the `[` turns literal, so `a[*` and `x{[a,[b}` keep their wildcard and
  group. After one unclosed `[` every later `[` is literal. `[z-a` stays an invalid range.
- Tests match strings only, so no answer depends on the platform.
- Globset: 233 tests pass, 100% line and branch coverage, 0 failing members.



## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 2115a9f6 fe691e4c c83c5726.
- 2026-12-16: Doing -> Done. An ignore-file line with an unclosed [ matches that text literally, as ripgrep does
