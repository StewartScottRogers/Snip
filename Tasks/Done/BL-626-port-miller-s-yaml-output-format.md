---
id: BL-626
title: Port Miller's YAML output format
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-620]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/Output, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/YamlWriterRegistration.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Yaml/Output, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerYamlOutputDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOptionsCopy.cs, Original/Miller/Snip.Miller.UnitTests/MillerRedirectRecordWritersTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-626 — Port Miller's YAML output format

## Goal

`snip data --oyaml` writes YAML as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/output/record_writer_yaml.go`, over mlr's YAML library; read that library's source only once its licence is recorded (BL-624 does it; do it here if that has not landed). Writing needs no parser, so this does not wait for the reader.

Measured: records are items of one list, or documents separated by `---` with `--no-yarray`. In the list, `b:` with a map under it is indented by two and an array inside that by four more. Text that would read as something else is quoted (`"5"`, `"0x1F"`, `"yes"`), `x: y` in single quotes, a text of two lines as `|-`. Numbers lose their input text (`-0.50` becomes `-0.5`), unlike JSON output.

## Acceptance criteria

- [x] `--oyaml` and `--oyaml --no-yarray` match mlr 6.24.0 in `MillerYamlOutputDifferentialTests` for records from CSV and nested JSON, no records at all, and `put --oyaml -q 'tee > stdout, $*'`.
- [x] A table of at least forty texts (numbers in each base, `true`, `null`, `~`, dates, leading and trailing spaces, `#`, `: `, `- `, quotes, control characters, emoji, long lines, line ends) is written as mlr writes it.
- [x] Integers, floats, very large and very small numbers, and empty maps and arrays match mlr.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- **Licence of the YAML module (ADR-0003), confirmed 2026-12-23 before its source was read.** mlr v6.24.0's `go.mod`
  requires `go.yaml.in/yaml/v3 v3.0.6`. In the module archive from `proxy.golang.org`, `LICENSE` puts `apic.go`,
  `emitterc.go`, `parserc.go`, `readerc.go`, `scannerc.go`, `writerc.go`, `yamlh.go` and `yamlprivateh.go` under MIT
  ("Copyright (c) 2006-2010 Kirill Simonov", "Copyright (c) 2006-2011 Kirill Simonov") and every other file under
  Apache-2.0 ("Copyright (c) 2011-2019 Canonical Ltd"); `NOTICE` says "Copyright 2011-2016 Canonical Ltd." and names
  Apache-2.0. Both allow a derived work that keeps the notices. BL-624 records it in `Upstreams/Miller.md`.
- **Measured with mlr 6.24.0.** Each scalar goes through the library twice (`Node.Encode` writes and reads it, `Marshal` writes it again). So a text of two lines or more that starts with a tab stops mlr with
  `mlr: yaml: line 2: found a tab character where an indentation space is expected` and exit 1; snip does the same.
- **An mlr fault kept on purpose (ADR-0002).** In a list item, a text of several lines that starts with a space or a line break is written as `|4-` though its lines are indented by two. mlr reading its own output
  back then loses spaces (`"   x\n   y"` comes back as `" x\n y"`) or stops with an error. No such text was seen to read back as another type or as fields. With `--no-yarray` a top-level field is right.
- **`touches` widened** by `MillerOptionsCopy.cs` and its redirect test: `tee > stdout` ignored `--no-yarray` because the copy left out `WrapYamlOutputInOuterList` (no task in Doing names them); and by the library's `CLAUDE.md`.
- **For BL-625:** `YamlImplicitTypes` and `YamlTimestampText` hold the library's rules for which plain texts are numbers, words or timestamps. They answer yes or no, and count YAML 1.1's `yes`, `on` and base 60, which the reader takes as text.
- `snip --ai-help` still calls YAML unported: `MillerAiHelp.cs` is BL-629's, which makes the format list from the catalogues.
- An error in a redirect's writer ends snip with exit 1; mlr prints the first line, ends the redirect and exits 0 (or deadlocks). CSV and TSV schema errors take the same path in snip.
- Deeply nested JSON input overflows the stack in the JSON reader before it gets here: BL-647.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 31902334 51c9c43d 70e95bc8 960668a0.
- 2026-12-23: Doing -> Done. YAML output matches mlr 6.24.0: 42 differential cases, 0 members outside the quality gates
