---
id: BL-492
title: Tell commands when the reader of snip's output pipe is gone, so snip search exits 1 as rg does
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-066, BL-515]
touches: [Hosts/Snip/Snip.Console/Program.cs, Hosts/Snip/Snip.Console.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepRun.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Searching/ResultWriter.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepRunTests.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepAiHelp.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitLibrary/Snip.Fd.UnitLibrary.csproj, Original/Fd/Snip.Fd.UnitTests/FdCommandTests.cs, Original/Fd/Snip.Fd.UnitLibrary/TextWriterByteStream.cs, Original/Fd/Snip.Fd.UnitTests/TextWriterByteStreamTests.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslOutputHandlerManager.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Snip.Miller.Dsl.Evaluator.UnitLibrary.csproj, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslRedirectSeamTests.cs, Original/Jq/Snip.Jq.UnitLibrary/JqCommand.cs, Original/Jq/Snip.Jq.UnitLibrary/JqAiHelp.cs, Original/Jq/Snip.Jq.UnitLibrary/Snip.Jq.UnitLibrary.csproj, Original/Jq/Snip.Jq.UnitTests/JqCommandTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Original/Miller/Snip.Miller.UnitTests/MillerCommandTests.cs, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0176-snip-search-applies-ripgrep-s-file-rules-itself-prints-each-file-whole-and-refuses-what-is-not-ported.md]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-492 — Tell commands when the reader of snip's output pipe is gone, so snip search exits 1 as rg does

## Goal

When the program reading `snip`'s standard output has gone, a write to it fails, so a command can stop and end with its upstream's exit code. `snip search x big.txt | head -1` exits 1, as rg 16.0.0 does.

## Context

ADR-0176 records the difference. Measured in BL-067 with four 300,000-line files, on Windows and on Linux alike, three times on Windows: `x big.txt`, `-j1 x dir`, `--sort path x dir` and `--json x big.txt` piped to `head -1` exit 1 in rg and 0 in snip; `x dir`, `-c x dir` and `--files dir`, on several threads, exit 0 in both. Snip.Console opens standard output with `Console.OpenStandardOutput`, whose stream drops the broken pipe error on every platform. `RipgrepRun` already ends quietly on an IOException. A FileStream over the standard output handle would report the error. The other commands then see that IOException too: measure what each upstream does, and at least let none of them print a stack trace.

## Acceptance criteria

- [x] With the reader of its output gone, `snip search x big.txt` and `-j1 x dir` exit 1 with nothing on standard error, and `x dir` on several threads exits 0, as rg 16.0.0 does.
- [x] Every other ported command ends without an unhandled exception when the reader of its output has gone; a difference from its upstream's exit code is fixed or filed as a task.
- [x] ADR-0176's consequence about the pipe, and the KnownDifferences.txt line tagged BL-492, say what now happens or are removed.
- [x] Snip.Console meets the quality gates (Measure-CodeQuality.ps1).

## Notes

BL-496's lane has this built and measured on a local branch. `snip search` on several threads must count a file's match before it prints it, as rg does, or `x dir` would exit 1: that is one change in `RipgrepRun.cs`, which BL-486 holds.
- Claim of 2026-12-22 on lane 2 changed no code. BL-498 moved the standard streams into `Shared/StandardStreams`, where both the Windows and the Unix stream drop the broken pipe error, so `Program.cs` alone can no longer fix this. That library's CLAUDE.md wants a change there as its own task: BL-515. The `FileStream` the Context suggests is ruled out by the same file.
- The branch BL-496's lane is said to have was not among this repository's branches.
- What is left once BL-515 is Done: open standard output in `Program.cs` with its reporting stream; catch `OutputReaderGoneException` around `SnipCli.Run`, so no command prints a stack trace; count the match before the write in `RipgrepRun` when the walk is not serial, and after it when it is; then measure each command against its upstream. `RipgrepRun.cs`, `ResultWriter.cs` and `RipgrepRunTests.cs` were added to `touches` for the counting; no other task in Doing names them.
- Watch for commands that catch `IOException` around reading and writing together (such as `EzaListingWriter`, fzf's `FzfCandidateFeed` and `FzfStreamCandidates`): they could report a gone reader as a file that cannot be read. Found by search, not measured.
- BL-515 is built: `ProcessStandardStreams.OpenOutputReportingGoneReader` throws `OutputReaderGoneException` at every write once the reader has gone, so a `StreamWriter` over it throws again when it is flushed or disposed (ADR-0191).
- Delivered with ADR-0192. fd, jq and mlr exit non-zero when the reader has gone, so their commands catch the exception; `touches` was widened for that, and no other task in Doing names those files. What is left is BL-558 (141 off Windows), BL-559 (gdu `-o-`) and BL-560 (fd `-x -j1` and `-X`).

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f4ed41fc cfbc5e1a bdde1806 12a3fad7.
- 2026-12-22: Doing -> Blocked. needs RipgrepRun.cs, which BL-486 holds; clears when BL-486 is done, and the same lane then finishes it
- 2026-12-22: Blocked -> Backlog. Unblocked: BL-486 now Done
- 2026-12-22: Backlog -> Doing. Criteria at claim: f4ed41fc cfbc5e1a bdde1806 12a3fad7.
- 2026-12-22: Doing -> Backlog. needs BL-515: Shared/StandardStreams drops the broken pipe error on every platform, and a change there is its own task
- 2026-12-22: Backlog -> Doing. Criteria at claim: f4ed41fc cfbc5e1a bdde1806 12a3fad7.
- 2026-12-22: Doing -> Done. snip search exits as rg does when the reader has gone; fd, jq and mlr too; the rest filed as BL-558, BL-559 and BL-560
