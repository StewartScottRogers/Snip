---
id: BL-216
title: Port jq's string, format and regex builtins into Snip.Jq.Builtins.Strings
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240, BL-241, BL-242]
touches: [Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Strings.UnitTests, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Prelude/JqPrelude.cs, Documentation/Planning/Decisions/ADR-0147-jq-regexes-translate-oniguruma-perl-ng-into-dotnet.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-216 — Port jq's string, format and regex builtins into Snip.Jq.Builtins.Strings

## Goal

Snip.Jq.Builtins.Strings provides jq-1.8.2's string builtins (ascii_downcase, ltrimstr, split, join, explode, implode, tostring, tojson, fromjson, trim, ...), the @text @json @html @uri @csv @tsv @sh @base64 @base64d @base32 @base32d formats and the regex family (test, match, capture, scan, splits, sub, gsub).

## Context

Filed by BL-026. Regex: translate Oniguruma syntax and flags (g i x n s l p) to System.Text.RegularExpressions, measuring each against jq-1.8.2 (`"abc"|test("B";"i")` is true). One file per builtin, registered in the Evaluator's catalogue. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Every builtin and format above has a unit test pinning jq-1.8.2's measured output, including error messages for wrong input types.
- [x] Each regex flag has a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Builtins.Strings.UnitLibrary passes every gate.

## Notes

- C builtins here, one file each, registered by `JqStringBuiltins.Register`: startswith, endswith, split/1, trim, ltrim, rtrim, format/1 (behind @text @json @csv @tsv @html @uri @urid @sh @base64 @base64d) and _match_impl/3.
- builtin.jq's definitions over them (join, ltrimstr, rtrimstr, trimstr, match, test, capture, scan, splits, split/2, sub, gsub, ascii_downcase, ascii_upcase) were added additively, in builtin.jq's order, to `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Prelude/JqPrelude.cs` (BL-300, which owned Prelude, was Done). Touches widened to that file, ADR-0147 and the ADR index.
- jq-1.8.2 has no @base32 or @base32d: the tests pin its "base32 is not a valid format" error. tojson, fromjson, tostring, explode and implode are BL-240's and tested there.
- Regexes: Oniguruma Perl_NG translated into .NET; flags g i x n s l p each have a measured test; every known difference is in ADR-0147.

## Log

- 2026-12-17: Created.
- 2026-12-18: BL-240 (Done) already ported `tojson`, `fromjson`, `tostring`, `implode`, `explode`, `tonumber`, `infinite`, `nan`, `isinfinite`, `isnan` and `isnormal` in `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/` (see ADR-0131). Skip any of them this task lists; port the rest.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 3b287068 ae867bab 9cdf6397.
- 2026-12-18: Doing -> Done. String, format and regex builtins ported with measured tests; every quality gate passes
