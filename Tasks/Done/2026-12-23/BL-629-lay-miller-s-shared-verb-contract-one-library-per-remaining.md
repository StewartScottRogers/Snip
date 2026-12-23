---
id: BL-629
title: Lay Miller's shared verb contract, one library per remaining verb family, and port seqgen
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-422]
touches: [Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests, Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Records.UnitTests, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Fields.UnitTests, Original/Miller/Snip.Miller.Verbs.Values.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Values.UnitTests, Original/Miller/Snip.Miller.Verbs.Nesting.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Nesting.UnitTests, Original/Miller/Snip.Miller.Verbs.Tallies.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Tallies.UnitTests, Original/Miller/Snip.Miller.Verbs.Charts.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Charts.UnitTests, Original/Miller/Snip.Miller.Verbs.Summaries.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Summaries.UnitTests, Original/Miller/Snip.Miller.Verbs.Sampling.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Sampling.UnitTests, Original/Miller/Snip.Miller.Verbs.BootstrapCi.UnitLibrary, Original/Miller/Snip.Miller.Verbs.BootstrapCi.UnitTests, Snip.slnx, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSeqgenDifferentialTests.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/IRecordSink.cs, Original/Miller/Snip.Miller.Records.UnitTests/RecordListSinkTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerChain.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/MillerAiHelpTests.cs, Documentation/Product/Upstreams/Miller.md, Documentation/Planning/Decisions/ADR-0240-a-miller-verb-can-emit-a-record-with-a-context-of-its-own.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-629 — Lay Miller's shared verb contract, one library per remaining verb family, and port seqgen

## Goal

`snip data seqgen` answers as mlr 6.24.0 does, and every other remaining verb family has a library that is already wired in, so its port changes only its own folders.

## Context

ADR-0233 fixes the design; this task builds its "Verbs" half and one verb that proves it.

- `Snip.Miller.Verbs.Contracts` (references `Snip.Miller.Records` only) holds `VerbEntry` (name, usage, parse, whether the verb ignores input), the argument cursor and flag loop, a two-step parse result (`Construct(VerbSurroundings)`), `VerbSurroundings`, `VerbStoppedException` and one `MillerRegex`. `Snip.Miller.Verbs.Reshape` has the nearest shape to start from (`VerbParseResult`, `VerbFlagLoop`, `VerbArgumentCursor`, `MillerRegex`). Leave Basic, Reshape, Stats and Join as they are. If BL-490 has landed, use its `Shared/GoRegex` instead of another regex copy.
- `VerbSurroundings` gives a verb: a DSL built-in by name (from `DslVerbEnvironment.Functions` and `.FunctionContext`), the run's random draws (`FunctionContext.RandomSource`, the one `urand` uses), a text file's contents or Go's error for it, standard error for warnings, `--flatsep`, and type inference (`-O`).
- One adapter, `VerbWiring/FamilyVerbAdapter.cs`, serves every family. It turns `VerbStoppedException` into `MillerStopException`, which `MillerRecordStream` already answers with exit 1.
- Each family library exposes one public catalogue (`RecordsVerbCatalogue.Verbs` and so on), empty here except for seqgen in `Snip.Miller.Verbs.Records`. `MillerVerbCatalogue` lists all nine once. Add the projects with `.claude/skills/new-project/SKILL.md`, each with its `CLAUDE.md`.
- Three things today name single verbs and would make every port change a shared file: the count of 27 in `MillerVerbCatalogueTests`, `sec2gmtdate` as the unported example in `MillerHelpTests`, and the written verb and format lists in `MillerAiHelp`. Drop the count, let `MillerRun` and `MillerHelp` be given the ported verbs so a test can leave one out, and make the help lists from `MillerVerbCatalogue` and the format catalogues.
- `MillerVerbScan.Consumed(end, ignoresInput)` exists for seqgen, but `MillerRun.ScanVerb` never passes it.

Measured seqgen: `seqgen --stop 2 then put '$y=$i*2' nosuch.csv` never opens the file, exit 0; after `cat then` it still emits its own counters; `--step 0 --stop 5` gives `mlr seqgen: step must not be zero unless start == stop`, exit 1; `--start 1 --stop 1 --step 0` gives no record (this line said one until BL-629 measured it again); `--start x` gives `mlr seqgen: start value should be number; got "x"`, exit 1.

## Acceptance criteria

- [x] `snip data seqgen --help`, integer, float and negative steps, `-f`, seqgen first and later in a chain, and each measured case in Context match mlr 6.24.0 in `MillerSeqgenDifferentialTests`.
- [x] A verb added to a family's catalogue is reached by `snip data`, `-l`, `help verb` and `snip --ai-help` with no change in `Snip.Miller.UnitLibrary`; a unit test shows it for the ai-help list and for one verb left out of the ported verbs.
- [x] An unported verb still answers `snip data: verb X is not yet ported from Miller.` with exit 2, pinned by a unit test that names no real verb's port status.
- [x] A unit test of `FamilyVerbAdapter` pins that `VerbStoppedException` loses the output in flight, writes its text and exits 1.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Contracts.UnitLibrary,Snip.Miller.Verbs.Records.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

- `touches` widened, no task in Doing naming them: `IRecordSink.cs`, `RecordListSinkTests.cs` and `MillerChain.cs` because mlr gives a held or generated record its own `NR` and `FILENAME`, which ten ports need (ADR-0240); `MillerAiHelpTests.cs` for the help lists; and the documents that describe the wiring.
- BL-490 had not landed, so `Snip.Miller.Verbs.Contracts` holds one regex copy; BL-490 now names it.
- Filed: BL-655 (older verbs hand on the wrong `NR`), BL-656 (stop early after `head`).

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b006b0d7 d98ba9f0 72cf0761 2bb14f4f 867994be.
- 2026-12-23: Doing -> Done. The verb contract, nine wired-in family libraries and seqgen landed; seqgen matches mlr 6.24.0 in every differential case.
