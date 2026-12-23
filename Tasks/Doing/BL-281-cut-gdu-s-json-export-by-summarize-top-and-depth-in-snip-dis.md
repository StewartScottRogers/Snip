---
id: BL-281
title: Cut gdu's JSON export by --summarize, --top and --depth in snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonExportShape.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonExportShapeTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-281 — Cut gdu's JSON export by --summarize, --top and --depth in snip disk

## Goal

snip disk -o with -s, -t or --depth writes the cut export gdu 6.0.0 writes.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. gdu's exportDir (internal/report/export.go): -s exports the root alone, -t N the root with the N largest files by apparent size under copies of their parent directories, --depth N the tree to depth N. Measured: -np -o - -s t/c writes only the root line; -np -o - -t 1 t/c the root and x.yaml.

## Acceptance criteria

- [ ] snip disk -np -o - -s, -t 1 and --depth 1 on fixture t write what the pinned gdu writes, timestamps aside.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d40abf8f 96de3cbe.
