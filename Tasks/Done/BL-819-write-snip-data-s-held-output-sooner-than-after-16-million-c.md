---
id: BL-819
title: Write snip data's held output sooner than after 16 million characters
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHeldText.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerWriterSink.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/MillerOutputTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerHeldTextTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerPassedCommentOutputTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/BatchedSourceTransformerTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerLongOutputDifferentialTests.cs, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-819 — Write snip data's held output sooner than after 16 million characters

## Goal

Several `snip data` runs in one process hold little output each, with the bytes and exit codes of mlr unchanged.

## Context

Found by BL-810. `MillerOutput.LargestHeldLength` is 16 million characters, and writing them makes a second copy: some 64 MB for each run. 16 MCP calls at once that each passed the limit of ADR-0348 took the server to 882 MB, against 436 MB for 16 `snip json` calls that returned as much as they may. Find out why so much is held (the order of records, printed text and errors, as mlr has it) and lower it as far as the order allows, or write the held text without the copy.

## Acceptance criteria

- [x] A unit test pins the new longest held length, and the differential tests of `snip data` pass.
- [x] The memory of 16 such calls at once is measured before and after and recorded in Notes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Why so much is held: mlr loses the whole batch when a fatal error ends the run, however large the batch is (measured: 0 bytes after 20 MB). A lower
  limit would leave output that mlr does not, so 16 Mi characters stay the limit while an error may still come. ADR-0446 has the design.
- `touches` widened: the held text got a class of its own, the record stream says when nothing can be lost any more, and tests used the old `StringWriter`.
- Measured (Release build, Windows, installed runtime), 16 runs in one process, each at its first write, highest working set before and after: printed ASCII text
  1,244 to 1,294 MB and 406 to 407 MB; `repeat` 1,281 to 1,307 MB and 330 to 331 MB; printed Greek text 1,240 MB and 671 MB; a table of 20,000 records
  with `--opprint` 947 to 957 MB and 273 to 274 MB.
- Through `snip-mcp`, 16 such calls at once: before, 3 or 4 of them ended with the error for too little memory; after, all 16 with the one for the
  500,000 characters. The largest worker process had 94 to 95 MB before and 41 MB after. 16 calls within the limit gave the same answers.
- Processor time of `cat` on a CSV file of 39 MB, 9 runs each, taken in turn: before, lowest 3,328 and median 4,016 ms; after, 2,906 and 3,953 ms.
- Full Miller comparison, once: 2,996 passed, 38 skipped, 20 failed. 19 were cases of `Read_TsvMarkOrEmptyLine_MatchesMlr` that hit their 120 s limit on the busy computer;
  alone, all 85 cases of the `Read_TsvMarkOrEmptyLine` tests passed in 67 s. The other, `CommandLineAsCmdPassesIt_MatchesMlr` with two missing files, fails now and then because mlr itself varies:
  9 of 200 runs named the first file. snip names the last, before and after this change.

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 06cbdbb6 08a485bc 45a3a303.
- 2026-12-25: Doing -> Done. snip data holds a batch's output in a quarter of the memory for ASCII text and half for other text, writes it in pieces, and holds nothing once the verbs have ended; what an error loses or keeps is as before.
