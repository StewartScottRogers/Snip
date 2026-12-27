---
id: BL-906
title: Read a size past 64 bits in snip disk -f as gdu does on arm64
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json, Original/Gdu/Snip.Gdu.Report.UnitTests/Json, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlDecoder.cs, Original/Gdu/Snip.Gdu.Options.UnitTests/GduConfigLoaderTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduExportDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0477-snip-disk-converts-a-float-to-an-integer-as-gdu-does-on-the-processor-it-runs-on.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-906 — Read a size past 64 bits in snip disk -f as gdu does on arm64

## Goal

`snip disk -f` reads a size past 64 bits as gdu 6.0.0 does on the same kind of processor.

## Context

First gdu comparison on a Mac (BL-869): Integration run 51605342217 at c11390b7, job 159531579717, macOS arm64. `Import_CraftedExport_MatchesGdu` with `"dsize":1e19` and `-s --no-prefix` fails there and passes on Windows and Linux x64. gdu prints a total of -9223372036854775806 and snip -9223372036854775805. The likely cause, not confirmed: Go leaves the conversion of such a float to the processor, where x64 gives the lowest 64-bit integer and arm64 the highest, and snip always does as x64 (`GoJsonNumber`). BL-815 is the like for jq.

## Acceptance criteria

- [x] The row passes on macOS arm64 or its difference is in `KnownDifferences.txt` with the reason, and it still passes on x64.
- [x] NaN, infinity where it can be read, negative values and other options that convert a float are looked at too.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- **Open: only the first criterion.** The code is done (ADR-0477). macOS arm64 has not run it. To close: read the macOS
  Integration job of a run that includes this change; `Import_CraftedExport_MatchesGdu` must pass there. Then tick and finish.
- Checked on Linux arm64 (emulated) with gdu 6.0.0 and a published snip: the five one-level rows of that test and the config
  values 9223372036854775808.0, 1e19, -1e19, -.inf, .nan and 2.9 gave the same answers (where a config file is ignored, the
  listing that follows differed only in the probe's own files). x64 Windows: 73 of 73 export and config differential tests pass.
- Negative numbers give the smallest int64 on both processors, and a negative `ino` is not read. NaN cannot be written in JSON,
  and a number past a float64 is not read. Config `.nan` is refused on both.
- Two more conversions differed and are fixed: an `ino` or `dev` of 2^64 or more (on x64 too, where gdu gives 2^63 and snip gave
  the largest uint64), and a config value of 2^63 for an int setting.
- `mtime` out of the years 1 to 9999 is dropped by snip on both processors; only gdu's terminal UI could show what gdu keeps,
  and that was not measured.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low: only a size past 64 bits in a hand-made export, on arm64
- 2026-12-26: Deferred -> Backlog. Raised to Normal: its row fails in the macOS Integration job (run 52030907530), so the published results show a failure.
- 2026-12-26: Backlog -> Doing. Criteria at claim: e6c45848 77ec7c04 8374a2f7.
- 2026-12-26: Doing -> Blocked. Code done; only the macOS arm64 criterion is open: the coordinating session or anyone who reads the macOS Integration job of a run with this change can close it.
- 2026-12-27: Blocked -> Doing. Criteria at claim: e6c45848 77ec7c04 8374a2f7.
- 2026-12-27: Doing -> Done. The 1e19 rows of Import_CraftedExport_MatchesGdu passed on macOS in Integration run 52066171464 at df1094e7; Windows and Linux passed too
