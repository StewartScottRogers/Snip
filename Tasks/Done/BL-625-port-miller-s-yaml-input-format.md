---
id: BL-625
title: Port Miller's YAML input format
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-620, BL-624]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/Input, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/YamlReaderRegistration.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Snip.Miller.Formats.UnitLibrary.csproj, Original/Miller/Snip.Miller.Formats.UnitTests/Yaml/Input, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerYamlInputDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue/InputFormatSettings.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/FixedWidth/GoQuotedText.cs, Original/Miller/Snip.Miller.Formats.UnitTests/FixedWidth/GoQuotedTextTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitTests/MillerFormatSettingsTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-625 — Port Miller's YAML input format

## Goal

`snip data --iyaml` reads YAML as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/input/record_reader_yaml.go`. `Snip.Miller.Yaml` gives the nodes; this resolves types, aliases and `<<` as mlr's YAML library decodes them, then makes records.

Measured: a document is one record or an array of them, and `---` separates documents; `0x1F` becomes 31, `~` null, `yes` text, `2020-01-01` the text `2020-01-01 00:00:00 +0000 UTC`, and `"7"` stays text; `<<: {q: 2}` merges. Errors, each exit 1: `mlr: yaml: unknown anchor 'b' referenced`; `mlr: yaml: unmarshal errors:` and `  line 2: mapping key "a" already defined at line 1`; `mlr: valid but unmillerable YAML: expected map (object); got string`. With `a: 1`, `---`, `- 3`, only the error is printed, not the first record.

Security: aliases can make a small file expand without end. mlr stops with `mlr: yaml: document contains excessive aliasing`; Snip must stop there too, before it builds the values.

## Acceptance criteria

- [x] `--iyaml` to JSON, CSV and DKVP matches mlr 6.24.0 in `MillerYamlInputDifferentialTests` for every case in Context, each scalar type, nested collections, several documents and empty input.
- [x] `join -i yaml` and `--y2j` match mlr there.
- [x] The nine-level alias file (`a: &a [x,x,x,x,x,x,x,x,x]`, then each next key an array of nine aliases of the one before) gives the aliasing error in a unit test, without the expanded values being built.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- `touches` widened (no other task in Doing named these): the batch size reaches the reader through `InputFormatSettings` and `MillerFormatSettings`; the errors quote text as Go does, for which `GoQuotedText` escaped too little; `MillerComparer` gets a YAML file for `join`; ADR-0253 and `KnownDifferences.txt` record the limits.
- Bytes come from the `StreamReader` the reader is given, so `MillerDiskFiles` and `IMillerFiles` did not change.
- Filed BL-663 (nesting past 1,000 levels; BL-658 has the same fault in JSON) and BL-664 (the name of the computer's own zone in a timestamp).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: eee2f3f4 17f16b67 b4a93eba 960668a0.
- 2026-12-23: Doing -> Done. YAML input reads as mlr 6.24.0 reads it: 45 differential cases match; quality gates and all fast tests pass. ADR-0253 records Snip's own limits; BL-663 and BL-664 follow.
