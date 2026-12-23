---
id: BL-281
title: Cut gdu's JSON export by --summarize, --top and --depth in snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonExportShape.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonExportShapeTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonExportTopFiles.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonExportedDirectory.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonAnalysisWriter.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/InMemoryScanTree.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListingSelector.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduExportDifferentialTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0132-gdu-command-wiring-and-the-options-it-does-not-port-yet.md, Documentation/Planning/Decisions/ADR-0249-a-cut-gdu-export-shapes-what-the-writer-asks-for-and-uses-no-stack-for-depth.md, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskUsageTotals.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskUsageTotalsTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-281 — Cut gdu's JSON export by --summarize, --top and --depth in snip disk

## Goal

snip disk -o with -s, -t or --depth writes the cut export gdu 6.0.0 writes.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. gdu's exportDir (internal/report/export.go): -s exports the root alone, -t N the root with the N largest files by apparent size under copies of their parent directories, --depth N the tree to depth N. Measured: -np -o - -s t/c writes only the root line; -np -o - -t 1 t/c the root and x.yaml.

## Acceptance criteria

- [x] snip disk -np -o - -s, -t 1 and --depth 1 on fixture t write what the pinned gdu writes, timestamps aside.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` widened on 2026-12-23 (no task in Doing names these files): the cut needs `JsonAnalysisWriter` to ask the shape, the export must use no stack for depth (so the writer and `DiskListingSelector`'s walk for the top files too), and the tests, the measurements and the ADR go with it.
- Decision: ADR-0249. In gdu `-s` wins over `-t`, which wins over `--depth`, and a cut export never has a directory's own `dsize`.
- Measured on a real tree of 5,000 levels: `-o -` ended with a stack overflow in the scanner's `DiskUsageTotals`, before the export began, where gdu wrote it. It now adds up without recursion; `touches` widened for that too.
- Filed BL-649 for the recursion left in `--db`, `--depth` listings and `-f`.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d40abf8f 96de3cbe.
- 2026-12-23: Doing -> Done. snip disk -o with -s, -t or --depth writes gdu's cut export, and -o works at any depth of tree
