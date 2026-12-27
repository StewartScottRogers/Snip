---
id: BL-962
title: Find in snip json and snip find what a negated class and then a word boundary match
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-960]
touches: [Shared/DotNetRegex, Directory.Build.props, .claude/skills/new-project/SKILL.md, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Strings.UnitTests, Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests]
requirement: none
created: 2026-12-25
completed: 2026-12-25
---
# BL-962 — Find in snip json and snip find what a negated class and then a word boundary match

## Goal

`snip json` and `snip find` match a negated class, `\W` or `\D` repeated before a word boundary as jq 1.8.2 and fd 10.5.2 do.

## Context

Found in BL-960. .NET's engine that backtracks gives back no character of a repetition such as `[^a-z]+` or `[^0-9]+` before `\b`, nor of `\W+`, `\D+` or `-+` before
`\B` (ADR-0441 has the exact shapes). `snip search` works around it in `BoundaryRepetitionRewriter`; `snip json` always uses that engine, and
`snip find` does for a pattern with a look-around, such as `\b{start}`. Measured on `"aa 12-x, ab--cd"`:

| `snip json` | jq | snip |
|---|---|---|
| `test("[^a-z]+\\b-")` | `true` | `false` |
| `gsub("[^a-z]+\\b-";"#")` | `"aa#x, ab--cd"` | unchanged |
| `gsub("[^0-9]+\\b ";"#")` | `"#12-x, ab--cd"` | unchanged |
| `gsub("\\W+\\B";"#")` | `"aa 12-x# ab#-cd"` | unchanged |
| `gsub("-+\\B";"#")` on `"ab---cd"` | `"ab#-cd"` | unchanged |
| `[match("\\D+\\B.";"g").string]` | `["aa","-x, ab--cd"]` | `[]` |

`fd '[^a-z]+\b-\b{start}'` and `fd '[^a-z]+\b-x\b{end}'` list a file `aa 12-x`; `snip find` lists nothing. Without `\b{...}` it is right.
`snip data` has an engine of its own and `csvgrep -r` found the row with each such pattern; no syntax of `snip view` holds such a repetition.

The rewriter reads expressions with `PatternAtomReader` of Snip.Ripgrep.Matcher, which another upstream may not reference (ADR-0004): move what is needed to a library in
`Shared/`, or write the classes where each port translates its pattern. Add the folders to `touches` when that is decided.

## Acceptance criteria

- [x] Differential tests compare the patterns of the table with jq 1.8.2, and the two of `snip find` with fd 10.5.2.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- `touches` widened: the rewriter and the reader of .NET expressions move from Snip.Ripgrep.Matcher to a new library, `Shared/DotNetRegex`, which `snip search`,
  `snip json` and `snip find` all use. It works on .NET expressions alone, so it assumes nothing of what jq or Rust mean by `\w`.
- `snip json` against jq 1.8.2 with random patterns, each with a repetition before a boundary and random flags, in `match`, `test`, `capture`, `scan`, `split`, `splits`, `sub` and
  `gsub`: 24,000 patterns, 1,241 differed before and 215 now. Each of these 215 differed before as well. Sorted by shape, not looked into one by one, they are possessive or atomic repetitions in a
  group that may be left out, look-behinds jq refuses, matches inside the bytes of one character, and 4 lazy repetitions of what can match no text (BL-965).
- `snip find` against fd 10.5.2, 250 random patterns with `\b{start}` and the like on 8 names: 22 differed before, none now.
- `snip search` against rg 16.0.0 after the move: 3,000 random patterns, none differ. Speed on 17 MB, 16 alternating rounds, median CPU ms before / now: `\w+` 2,250 / 2,000,
  `\w+\b` 2,250 / 2,234.
- Found on the way: .NET's exception that ends `snip json` on `(?>(?:-*)+?-)x`, as it did before (BL-965).

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: ea80046c db405df1.
- 2026-12-25: Doing -> Done. snip json and snip find find these matches as jq and fd do, with the rewriter of snip search in Shared/DotNetRegex
