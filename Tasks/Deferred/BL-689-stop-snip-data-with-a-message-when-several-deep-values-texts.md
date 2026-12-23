---
id: BL-689
title: Stop snip data with a message when several deep values' texts together pass a .NET string's length
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-663]
touches: [Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary/RecordTexts.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitTests/DeeplyNestedValueTests.cs, Original/Miller/Snip.Miller.Verbs.Output.UnitLibrary/SplitFileNames.cs, Original/Miller/Snip.Miller.Verbs.Output.UnitTests/SplitVerbTests.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/NestImplodeMatchingFieldsTransformer.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/NestImplodeValuesAcrossRecordsTransformer.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/NestImplodeValuesAcrossFieldsTransformer.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-689 — Stop snip data with a message when several deep values' texts together pass a .NET string's length

## Goal

`grep`, `split -g` and `nest --implode` stop with exit 1 and the message of `MillerTextTooLongException` when the text they join from several values is longer than a .NET string can be, instead of with .NET's `OutOfMemoryException`.

## Context

Found by BL-687 by reading the code. `MillerValueString.Of` refuses one value whose text is too long (ADR-0265), but two fields of arrays nested 17,000 deep are under the limit each and over it together, and `string.Join` then throws `OutOfMemoryException`. `split -g` also escapes the text, which makes it up to three times as long, for a file name no file system takes. The exception can be caught (the MCP server does), so no host ends; the console prints a .NET trace. `MillerValueString.CodePointLengthOf` counts a text without making it. Tests must not build texts of hundreds of megabytes: check the length before the text is made, and test that check with one value nested 100,000 deep beside a short one.

## Acceptance criteria

- [ ] Unit tests show each of the three verbs throwing `MillerTextTooLongException` for values whose joined text is too long, before any text is made.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
