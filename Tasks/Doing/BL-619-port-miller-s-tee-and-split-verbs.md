---
id: BL-619
title: Port Miller's tee and split verbs
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-618]
touches: [Original/Miller/Snip.Miller.Verbs.Output.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Output.UnitTests, Snip.slnx, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/OutputVerbAdapter.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbOutputs.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbCatalogue.cs, Original/Miller/Snip.Miller.UnitLibrary/IMillerFiles.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/OutputVerbAdapterTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerVerbOutputsTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerDiskFilesTests.cs, Original/Miller/Snip.Miller.UnitTests/FakeMillerFiles.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerOutputVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-619 — Port Miller's tee and split verbs

## Goal

`tee` and `split` write the files, and start the command, that mlr 6.24.0 does, and write nothing through the MCP server.

## Context

See ADR-0233. These verbs take main output flags of their own (`tee --ojson`), so they need their own adapter, as `join` has. The library defines the seam it writes through; `MillerVerbOutputs` implements it over what `put`'s redirects use (`DslVerbEnvironment.Redirects`: files, pipes, record writers). Upstream: `pkg/transformers/{tee,split}.go`.

Security (ADR-0213):

- Every file, folder and command goes through `MillerDiskFiles.Open` and `MillerProcesses.Start`, which ask `SideEffectGate` first. `split --folder` makes the folder when it is missing (measured), which is a new write: add `CreateDirectory` to `IMillerFiles`, and ask `SideEffectGate.ThrowIfFileWriteRefused` in `MillerDiskFiles` before it.
- `split -g` puts data in file names. mlr escapes it (`../../x/y z` becomes `split_..%2F..%2Fx%2Fy+z.csv`); without that, a data file could choose where Snip writes. Only `-e` turns it off, as upstream.
- `tee -p` runs its argument in a shell, as `mlr` does: never put record data in the command.

Measured: a file that cannot be opened gives `mlr: open nodir/x.csv: ...`, exit 1. `tee` with no name gives `mlr tee: filename or command required`. `split` without a mode gives `mlr split: -n, -g, or -s is required`, with two `mlr split: -n, -g, and -s are mutually exclusive`. `-g a --prefix p` names its files by value (`p_1.csv`, `p_3.csv`), `-n` and `-m` by number from 1. A record without the `-g` field goes to `split_ungrouped.csv`. `split -g` on 3,000 distinct values writes 3,000 files, exit 0.

## Acceptance criteria

- [ ] `--help`, each option, an unknown option and a missing value of both verbs match mlr 6.24.0 in `MillerOutputVerbsDifferentialTests`, the written files included.
- [ ] `split` matches mlr's files for `-n`, `-m`, `-g` with one and two fields, `--prefix`, `--suffix`, `--folder` (missing and present), `-a`, `-v`, `-j`, `-e`, and an output flag such as `--ojson`.
- [ ] A `-g` value of `../../x/y z` writes the escaped name in the current folder, pinned by a differential test.
- [ ] `split -g` on 3,000 distinct values writes 3,000 files, exit 0.
- [ ] Under `SideEffectGate.StartRefusing`, `tee x`, `tee -p cmd`, `split -n 1` and `split -n 1 --folder new` create no file or folder and start no program, each pinned by a unit test over the real `MillerDiskFiles` and `MillerProcesses`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Output.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

- From BL-620: `head` can now stop the input early (`IInputLimitingTransformer` in `Snip.Miller.Records`). `tee` or `split` placed before `head` must still get every record, so pin that with a test against mlr.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 1430c826 9c8d779c cbafd8a8 34b53f4c 8097f046 ead9795b.
