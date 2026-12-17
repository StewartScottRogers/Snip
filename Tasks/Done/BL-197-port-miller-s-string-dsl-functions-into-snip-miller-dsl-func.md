---
id: BL-197
title: Port Miller's string DSL functions into Snip.Miller.Dsl.Functions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-188]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/String]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-197 — Port Miller's string DSL functions into Snip.Miller.Dsl.Functions

## Goal

Snip.Miller.Dsl.Functions implements Miller's string functions, each giving mlr 6.24.0's answer: base64_decode base64_encode capitalize clean_whitespace collapse_whitespace contains format gssub gsub hex_decode hex_encode index latin1_to_utf8 leftpad lstrip regextract regextract_or_else rightpad rstrip ssub strip strlen strmatch strmatchx sub substr substr0 substr1 tolower toupper truncate unformat unformatx utf8_to_latin1 ..

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Register them in the class's registrar file that BL-188 laid down, one file per function or small family inside the folder. UTF-8 aware lengths and substr (substr is 0-up, substr0/substr1), format_values; sub/gsub/regextract/regextract_or_else/matchx with Miller's regex dialect (case-insensitive 'i' suffix), toupper/capitalize/lstrip/clean_whitespace, strrev on graphemes as measured, unformat and unformatx. leafcount and percentile belong to other classes.

## Acceptance criteria

- [x] Every function this task names is registered and callable through the name table with Miller's arity.
- [x] Each function has unit tests whose expected values were measured with mlr -n put 'end{print ...}' on the pinned binary, including absent and empty inputs and type errors ((error)).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate for the code under String.

## Notes

- 2026-12-17 (lane 4): Ported all 35 String-class names in the name table (the 34 the goal lists plus `.`, the dot operator, which the table puts in this class) into `String/`, one file per family: CaseFunctions, WhitespaceFunctions, LengthFunctions (strlen truncate leftpad rightpad), SubstringFunctions (substr substr0 substr1 contains index), EncodingFunctions (base64, hex, latin1), FormatFunctions (format unformat unformatx), RegexFunctions (sub gsub regextract regextract_or_else strmatch strmatchx), LiteralSubstitutionFunctions (ssub gssub) and DotFunction, sharing MillerRegex (Miller's `"..."i` dialect, Go's FindAll empty-match rule, `\0`-`\9` captures) and MillerStringText (Go's String(), rune counting).
- Every expected value in the String tests was measured with `mlr -n put 'end{v = ...; print typeof(v); print v}'` on the pinned mlr 6.24.0 (Windows). An error input was made with `strlen(1)`: a bare `error` in mlr's DSL is a local variable, so it reads as absent.
- Where mlr cannot be matched, ADR-0113 decides: base64_decode and hex_decode give their bytes' hex as a string (prints the same; typeof differs, as snip has no bytes kind); utf8_to_latin1 keeps U+0080..U+00FF as characters; an empty pad pads nothing (mlr loops forever; measuring `leftpad("a",5,"")` hung the lane's mlr until it was killed); a pattern that does not parse throws MillerRegexException with mlr's message, for the evaluator to print and exit 1 (wiring that into the evaluator is outside this task's touches); a map or array with members gives (error) where mlr splices JSON.
- strrev and format_values are not in mlr 6.24.0's String class (format_values is a verb), so they are not here.
- Quality: `Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary` reports 0 failing members. GeneratedRegex was replaced by static Regex fields because the generator's code counted against coverage. `dotnet build Snip.slnx` is clean and the fast tests are green. CI on Linux and macOS: these tests touch no file system, path or process, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: da9ea39f fae3d59f c9ab67a3.
- 2026-12-17: Doing -> Done. Miller's 35 string-class DSL functions are registered and give mlr 6.24.0's measured answers
