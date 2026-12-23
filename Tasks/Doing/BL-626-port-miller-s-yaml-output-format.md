---
id: BL-626
title: Port Miller's YAML output format
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-620]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/Output, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/YamlWriterRegistration.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Yaml/Output, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerYamlOutputDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-626 — Port Miller's YAML output format

## Goal

`snip data --oyaml` writes YAML as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/output/record_writer_yaml.go`, over mlr's YAML library; read that library's source only once its licence is recorded (BL-624 does it; do it here if that has not landed). Writing needs no parser, so this does not wait for the reader.

Measured: records are items of one list, or documents separated by `---` with `--no-yarray`. In the list, `b:` with a map under it is indented by two and an array inside that by four more. Text that would read as something else is quoted (`"5"`, `"0x1F"`, `"yes"`), `x: y` in single quotes, a text of two lines as `|-`. Numbers lose their input text (`-0.50` becomes `-0.5`), unlike JSON output.

## Acceptance criteria

- [ ] `--oyaml` and `--oyaml --no-yarray` match mlr 6.24.0 in `MillerYamlOutputDifferentialTests` for records from CSV and nested JSON, no records at all, and `put --oyaml -q 'tee > stdout, $*'`.
- [ ] A table of at least forty texts (numbers in each base, `true`, `null`, `~`, dates, leading and trailing spaces, `#`, `: `, `- `, quotes, control characters, emoji, long lines, line ends) is written as mlr writes it.
- [ ] Integers, floats, very large and very small numbers, and empty maps and arrays match mlr.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 31902334 51c9c43d 70e95bc8 960668a0.
