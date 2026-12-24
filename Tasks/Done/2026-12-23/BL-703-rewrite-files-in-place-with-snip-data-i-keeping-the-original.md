---
id: BL-703
title: Rewrite files in place with snip data -I, keeping the original when a run fails
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-702]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInPlaceRun.cs, Original/Miller/Snip.Miller.UnitLibrary/IMillerFiles.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/FakeMillerFiles.cs, Original/Miller/Snip.Miller.UnitTests/MillerDiskFilesTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerInPlaceRunTests.cs, Original/Miller/Snip.Miller.UnitLibrary/IMillerReplacementFile.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskReplacementFile.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRewrittenFile.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerLosslessInput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerInputOpener.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Documentation/Planning/Decisions/ADR-0329-snip-data-i-replaces-a-file-only-with-the-complete-output-of-a-run-that-succeeded.md, Documentation/Planning/Decisions/README.md, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerInPlaceDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-703 — Rewrite files in place with snip data -I, keeping the original when a run fails

## Goal

`snip data -I` replaces each named file with the output of its own run, as mlr 6.24.0 does, and a run that fails leaves the original as it was.

## Context

Planned in BL-426. **This flag rewrites the user's files.** It must ask `SideEffectGate` (ADR-0213) before it creates the temporary file, so that a call through the MCP server changes nothing.

How the original is kept: write the output to a new file in the same folder, close it, and only when the run has succeeded move it over the original. On any failure, an unexpected exception included, delete the new file and leave the original. Never open the original for writing.

Measured with mlr 6.24.0, on copies:

- Each file is a run of its own: `-I --csv put '$c=NR.":".FILENAME.":".FILENUM' x.csv y.csv` starts `NR` and `FILENUM` at 1 in both, `head -n 1` keeps a record of each, `--seed` restarts, and `@` variables start empty. `print` and `emit` text goes into the file, and so do comments under `--pass-comments`, in their place among the records (measured in BL-517); standard output stays empty. `--from` names count as files.
- `nothing` leaves an empty file, exit 0.
- No file, `-n`, or a first verb such as `seqgen`: `mlr: -I option (in-place operation) requires input files.`, exit 1.
- A file that fails stops the run, exit 1; files before it stay rewritten, later ones are untouched. A missing file on Windows: `mlr: GetFileAttributesEx nosuch.csv: The system cannot find the file specified.`
- A data error, a failed assertion or a parse error leaves the original as it was. mlr on Windows then leaves its `mlr-in-place-<number>` file behind; snip deletes its own.
- With a prepipe: `mlr: input with --prepipe or --prepipex is not updateable in place`, exit 1. `file://` and `http://` names: `mlr: http://, https://, and file:// URLs are not updateable in place`, exit 1.
- A read-only file on Windows: `mlr: rename .\mlr-in-place-<number> x.csv: Access is denied.`, exit 1, original kept.
- `.bz2`: `mlr: bzip2 is not currently supported for in-place mode`, exit 1, original kept.
- `.gz` and `.z` on Windows: the same rename error, exit 1, because mlr still has the file open. Its source compresses the output again and keeps the file's mode elsewhere; that is not measured.
- `.zst`: mlr writes plain text under the `.zst` name, which it cannot read back.
- A folder: mlr did not end within 10 s.

Differences to keep, each with a line in `KnownDifferences.txt`: no temporary file left behind; `.gz` and `.z` recompressed on every platform; `.zst` refused like `.bz2`; a folder is an error.

**Text that is not UTF-8.** snip replaces such bytes with U+FFFD until BL-640 (Deferred) lands. On standard output that is a visible difference; with `-I` it would destroy the user's data. Until then, `-I` must stop with an error and keep the original when the input holds bytes that are not valid UTF-8.

## Acceptance criteria

- [x] `MillerInPlaceDifferentialTests` compares the files, exit code, stdout and stderr with mlr on copies for the measured cases above that are not listed as differences.
- [x] Unit tests pin that the original keeps its bytes and no temporary file is left after a data error, a DSL failure, a write that fails half way and a move that fails.
- [x] A unit test pins that inside `SideEffectGate.StartRefusing` no file is created or changed.
- [x] A unit test pins that a file holding the byte 0xE9 in Latin-1 text keeps its bytes and the run exits 1.
- [x] A test off Windows pins that the file's mode is kept.
- [x] `-I` is gone from `MillerUnportedOptions`, and `snip --ai-help` names it as working.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

- 2026-12-23: `touches` widened to the new files for the replacement and the input check, `MillerInputOpener` (stops at input that would be lost), `MillerOutput` (records go to the file, `tee > stdout` does not), `MillerComparer` (a runner per case) and the ADR. No other task in Doing names them.
- Decisions, and what else was measured: ADR-0329.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 643aaf2c 6581c36c 233423c2 fd55a443 c5148e1a ab2f4b9c d006a1c9.
- 2026-12-23: Doing -> Done. snip data -I rewrites each file with its own run as mlr does, and keeps the original whenever a run fails (ADR-0329).
