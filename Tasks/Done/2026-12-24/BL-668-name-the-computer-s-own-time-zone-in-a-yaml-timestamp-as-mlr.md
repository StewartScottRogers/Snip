---
id: BL-668
title: Name the computer's own time zone in a YAML timestamp as mlr does in snip data
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-625]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/Input/YamlTimestampText.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue/InputFormatSettings.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Yaml/Input, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-668 — Name the computer's own time zone in a YAML timestamp as mlr does in snip data

## Goal

A YAML timestamp whose offset is the computer's own prints with that zone's abbreviation, as mlr 6.24.0 prints it.

## Context

BL-625 ported YAML input. Go's `time.Parse` takes the local zone when the offset in the text is the local one at that time, so on a computer in Central Europe mlr reads `2020-01-01T00:00:00+01:00` as `2020-01-01 00:00:00 +0100 CET`; snip gives `+0100 +0100`. Other offsets match. `YamlTimestampText` needs the local zone through a seam. mlr on Windows takes the zone from the registry, not from `TZ` (measured), and Go names it from its own table `zoneinfo_abbrs_windows.go`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the name of the zone in a rare kind of timestamp differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests with a fake local zone give Go's text for an offset that is the zone's own in summer, in winter and never.
- The line about it is gone from `KnownDifferences.txt`.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the name of the zone in a rare kind of timestamp differs.
