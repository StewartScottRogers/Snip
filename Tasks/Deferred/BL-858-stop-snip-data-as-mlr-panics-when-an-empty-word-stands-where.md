---
id: BL-858
title: Stop snip data as mlr panics when an empty word stands where a flag, verb or first file may
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary/MillerCommandLineParser.cs, Original/Miller/Snip.Miller.Options.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRunsAndErrorsDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-858 — Stop snip data as mlr panics when an empty word stands where a flag, verb or first file may

## Goal

`snip data` answers an empty word on its command line with mlr 6.24.0's panic, first line and exit 2.

## Context

Found by BL-661, which ran every verb of mlr with odd values of its flags and compared the panics with snip.

`parseCommandLinePassOne` in `pkg/climain/mlrcli_parse.go` reads the first character of each word where a flag, a verb or the first file name may stand (`args[argi][0]`), so an empty word there panics: `mlr cat ''`, `mlr --icsv ''` and `mlr cat -n '' in.csv` print `panic: runtime error: index out of range [0] with length 0`, exit 2, no output. snip answers with `mlr: open : ...` or `mlr: verb "" not found...`, exit 1. An empty word after the first file name (`mlr cat t.csv ''`) and after `then` does not panic, and both programs agree there. ADR-0124 says how panics are answered.

The other panics that run found are answered alike, but for `head` and `tail` with `-n -9223372036854775808`, which ADR-0124 leaves out on purpose, and the number in the text of BL-860.

## Acceptance criteria

- [ ] Differential cases of an empty word after a main flag, after a verb's flags and as the only file name give mlr 6.24.0's exit code 2, output and first line of standard error.
- [ ] Differential cases of an empty word after `then` and after the first file name still match.
- [ ] The fix has a unit test in `Snip.Miller.Options.UnitTests`; dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
