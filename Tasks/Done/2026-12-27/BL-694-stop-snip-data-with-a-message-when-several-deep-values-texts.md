---
id: BL-694
title: Stop snip data with a message when a text it makes would be longer than a .NET string
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-663, BL-667]
touches: [Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary/RecordTexts.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitTests/DeeplyNestedValueTests.cs, Original/Miller/Snip.Miller.Verbs.Output.UnitLibrary/SplitFileNames.cs, Original/Miller/Snip.Miller.Verbs.Output.UnitTests/SplitVerbTests.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/NestImplodeMatchingFieldsTransformer.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/NestImplodeValuesAcrossRecordsTransformer.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/NestImplodeValuesAcrossFieldsTransformer.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitTests, Original/Miller/Snip.Miller.Verbs.Nesting.UnitLibrary/JsonStringifyVerb.cs, Original/Miller/Snip.Miller.Verbs.Nesting.UnitTests/JsonStringifyVerbTests.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/RecordText.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerJoinedText.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerTextTooLongException.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValueString.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Records.UnitTests/MillerJoinedTextTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-694 — Stop snip data with a message when a text it makes would be longer than a .NET string

## Goal

`grep`, `split -g`, `nest --implode` and `json-stringify --jvstack` stop with exit 1 and the message of `MillerTextTooLongException` when the text they make is longer than a .NET string can be, instead of with .NET's `OutOfMemoryException`.

## Context

Found by BL-687 by reading the code. `MillerValueString.Of` refuses one value whose text is too long (ADR-0265), but two fields of arrays nested 17,000 deep are under the limit each and over it together, and `string.Join` then throws `OutOfMemoryException`. `split -g` also escapes the text, which makes it up to three times as long, for a file name no file system takes. The exception can be caught (the MCP server does), so no host ends; the console prints a .NET trace. `MillerValueString.CodePointLengthOf` counts a text without making it. Tests must not build texts of hundreds of megabytes: check the length before the text is made, and test that check with one value nested 100,000 deep beside a short one.

BL-850 asked the same for `json-stringify` and was merged into this task on 2026-12-24 (BL-928). Found by BL-667: `json-stringify --jvstack` of a list nested 100,000 deep, which YAML aliases or JSON give, took 4 GB and ended in .NET's `OutOfMemoryException`. `json_stringify($a, true)` already stops with the message, before the text is made.

## Acceptance criteria

- [x] Unit tests show each of the three verbs throwing `MillerTextTooLongException` for values whose joined text is too long, before any text is made.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [x] A unit test shows `json-stringify --jvstack` throwing `MillerTextTooLongException` for a list nested 100,000 deep, before any text is made.

## Notes

- `touches` widened: the length check is shared, so it lives in `Snip.Miller.Records` (BL-656 holds other files of that library only), and the reshape verbs join in `RecordText.cs`. No ADR: this applies ADR-0265's limit to joined texts.
- A joined text has its own message ("a text joined from several values would be N characters"), as the single value's message names a deeply nested value.
- Fixed on the spot, in the same code: `split -g` named the files of values that differ only in bytes that are not UTF-8 alike (`%EF%BF%BD`), so their records shared one file. Measured on mlr 6.24.0: `split_%E9.dkvp` and `split_%E8.dkvp`.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 0ba50470 45a3a303 9c1113f8.
- 2026-12-27: Doing -> Done. grep, split -g, nest --implode and json-stringify --jvstack stop with a message before making a text too long for a .NET string
