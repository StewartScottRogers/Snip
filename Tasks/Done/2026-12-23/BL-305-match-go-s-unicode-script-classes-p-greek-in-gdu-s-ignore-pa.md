---
id: BL-305
title: Match Go's Unicode script classes (\p{Greek}) in gdu's ignore patterns (Snip.Gdu.Scanner Filters/GoRegex)
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-130]
touches: [Shared/GoRegex, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Snip.Gdu.Scanner.UnitLibrary.csproj]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-305 — Match Go's Unicode script classes (\p{Greek}) in gdu's ignore patterns (Snip.Gdu.Scanner Filters/GoRegex)

## Goal

`snip disk -I '\p{Greek}'` (and every other Unicode script name Go 1.27's `regexp/syntax` accepts, in `\p{..}`, `\P{..}` and inside a bracketed class) matches the code points gdu 6.0.0 matches, instead of refusing the pattern.

## Context

BL-130 translates gdu's RE2 ignore patterns into .NET (`Filters/GoRegex`, ADR-0154). General categories come from .NET's `CharUnicodeInfo`, but .NET has no Unicode script data, so `GoRegexClassParser.TryUnicodeClass` throws `NotSupportedException` ("the Unicode script class `\p{Greek}` is not ported yet (BL-305)") for a script name, which gdu accepts (measured: `gdu -npa -I \p{Greek} t` exits 0). Go's script tables are `unicode.Scripts` in Go 1.27.4's `src/unicode/tables.go` (BSD-3-Clause, Unicode 17.0.0; licence recorded in ADR-0154). Build the script ranges by hand into `Filters/GoRegex` (a generated data file from Unicode's `Scripts.txt` or Go's tables, BCL only), fold them under `(?i)` as Go's `FoldScript` does, and drop the `NotSupportedException`.

## Acceptance criteria

- [x] A unit test shows `\p{Greek}`, `\P{Greek}`, `\p{Old_Italic}`, `\p{^Latin}` and `[\p{Han}a]` translate to patterns that match a code point of the script and refuse one outside it.
- [x] No Go script name (`unicode.Scripts`, Go 1.27.4) raises `NotSupportedException` any more.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Scanner.UnitLibrary passes every gate.

## Notes

Delivered with BL-490 (ADR-0263): the script tables are in `Shared/GoRegex`, and a pattern now becomes a program for Go's matcher instead of a .NET pattern. `gdu -I` measured with `.*\p{Greek}+`, `.*\p{Old_Italic}`, `.*\p{Garay}` and `.*\p{SignWriting}`: snip prints the same.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c037edc2 46f71657 b6b5ead5.
- 2026-12-23: Doing -> Done. Delivered with BL-490: gdu's ignore patterns match every Unicode script class through Shared/GoRegex (ADR-0263).
