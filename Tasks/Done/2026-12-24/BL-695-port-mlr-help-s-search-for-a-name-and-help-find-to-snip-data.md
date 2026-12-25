---
id: BL-695
title: Port mlr help's search for a name and help find to snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-698]
touches: [Original/Miller/Snip.Miller.Help.UnitLibrary, Original/Miller/Snip.Miller.Help.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpTopics.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHelpDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpSearch.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/MillerHelpSearchTests.cs, Documentation/Planning/Decisions/ADR-0269-snip-data-prints-millers-lists-whole-and-stops-its-descriptions-at-the-first-unported-part.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-695 — Port mlr help's search for a name and help find to snip data

## Goal

snip data help <any name> and help find <text> search flags, verbs, functions and keywords as mlr 6.24.0 does.

## Context

Both answer not yet ported, exit 2, since BL-425 (ADR-0269). They search the flags too, so BL-698 comes first. Upstream: `helpByExactSearch` and `helpByApproximateSearch` in `pkg/terminals/help/entry.go` at v6.24.0.

Measured: `help sec2gmt` prints the verb's usage and then the function's. `help nosuch` prints `No help found for "nosuch". Please try 'mlr help find nosuch' for approximate match.` and `See also 'mlr help topics'.`, exit 0. `help find` alone prints `mlr help find: need one or more things to search for.`, exit 1, on standard output. The search order is flags, verbs, functions, keywords, for each word given.

## Acceptance criteria

- [x] help sec2gmt, help nosuch, help -f, help find, help find sec2gmtd and help find nosuch match mlr 6.24.0 in MillerHelpDifferentialTests.
- [x] A search that reaches an unported verb or flag prints what comes before it, then answers that it is not yet ported, exit 2, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Help.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

- The search is in a class of its own, `MillerHelpSearch`, beside `MillerHelpTopics`; `touches` was widened for it, its tests, `MillerHelp.cs`
  (comments), the project instructions and ADR-0269, which now covers the search. No other task in Doing named these files.
- Measured with mlr 6.24.0: `help find` looks at names only, never at descriptions, and minds upper and lower case. After flags alone it also
  prints `No help found`, because its flag search always reports nothing found. Eight entries of its flag table are never reached by an exact
  name (`--c2m`, `--d2m`, `--j2m`, `--l2m`, `--n2m`, `--t2m`, `--x2m` a second time, and `--y2y`, which is also an alias of `--yaml`), but `find` prints
  them. `find` counts as a word like any other after the first. Everything goes to standard output, exit 0; only `help find` alone is exit 1.
  `--usage` is no flag of mlr: exit 1 on standard error.
- Bulk comparison on Windows, exit code, stdout and stderr: 5,097 command lines, 0 different. 4,920 gave mlr's bytes; 177 stopped at an unported part
  after a true beginning of mlr's output. They were `help`, `help find`, `help flag/verb/function/keyword` and `-C help [find]` for all 334 flag
  names (aliases included), 74 verbs, 266 functions and 55 keywords, `<verb> --help`, each name in the other case, `help find` for all 516 pairs of
  characters in the names, the 40 topics, 99 odd words and 36 runs with colour variables. It ran with `MSYSTEM` set, so without BL-758's
  wildcard expansion, which on Windows also changes a word such as `*` after `help`.
- The flags help calls unported are exactly the 14 a run refuses, both measured for every flag name but `-I`: `--dcf`, `--dkvpx`, `--errors-json`, `--idcf`,
  `--irecutils`, `--load`, `--mload`, `--no-auto-unsparsify`, `--nr-progress-mod`, `--odcf`, `--orecutils`, `--recutils`, `--time`, `--zstdin`. No verb or function
  is unported. `--cpuprofile` and `--traceprofile` are ignored by a run and described by help until BL-718.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0094eff6 058263ad 84305944.
- 2026-12-24: Doing -> Done. snip data help <name> and help find <text> search flags, verbs, functions and keywords as mlr 6.24.0 does.
