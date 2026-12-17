---
id: BL-190
title: Port Miller's boolean DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Boolean]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-190 — Port Miller's boolean DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's boolean functions, each giving mlr 6.24.0's answer: ! != !=~ && < <= <=> == =~ > >= ?: ?? ??? ^^ ||.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. Comparison across types (Miller's collating order of numbers, strings, booleans, maps), =~ and !=~ with capture setting (the capture result is returned to the caller, not stored here), ?: , ??, ???, logical operators with absent.

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under Boolean.

## Notes

- Plan: one file per family under Boolean/: LogicalFunctions (! && || ^^), ComparisonFunctions (== != < <= > >= <=>) with MillerCollectionEquality, RegexMatchFunctions (=~ !=~) with MillerRegex, MillerRegexMatchResult, MillerRegexParseException and MillerValueText, SelectionFunctions (?: ?? ???), MillerRelation; BooleanFunctionRegistrar registers all 16. Translated from Miller v6.24.0 pkg/bifs/booleans.go, cmp.go, regex.go, pkg/lib/regex.go and the short-circuit CST nodes in pkg/dsl/cst/builtin_functions.go; every expected value measured with the pinned mlr -n put 'end{print ...}'.
- Decisions (ADR-0091): functions take evaluated operands and give the CST node's value (short-circuiting stays with the evaluator); =~ returns its ten captures through RegexMatchFunctions.Match for the evaluator to keep; a regex literal reaches the function with its quotes (measured: "abc" =~ "/b/" false as a literal, true as a variable); a map or array left of =~ matches its multi-line JSON text (measured); a bad regex throws MillerRegexParseException with Go's message (mapping copied from Snip.Miller.Formats GoRegex, which a lane may not reference across libraries).
- Known divergence: [1, !1] == [1, !1] stops mlr 6.24.0 with an internal coding error; snip gives false. RE2 vs .NET regex syntax differences follow .NET.
- Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. dotnet build clean; fast tests green. Tests touch no file system or process, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f b2e8d1e4.
- 2026-12-17: Doing -> Done. Miller's 16 boolean DSL functions are registered and give mlr 6.24.0's measured answers
