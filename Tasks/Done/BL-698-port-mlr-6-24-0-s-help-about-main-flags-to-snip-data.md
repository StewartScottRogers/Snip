---
id: BL-698
title: Port mlr 6.24.0's help about main flags to snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Help.UnitLibrary, Original/Miller/Snip.Miller.Help.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpTopics.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHelpDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerMainFlagNames.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerSeparatorNames.cs, Documentation/Planning/Decisions/ADR-0269-snip-data-prints-millers-lists-whole-and-stops-its-descriptions-at-the-first-unported-part.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-698 — Port mlr 6.24.0's help about main flags to snip data

## Goal

snip data -g, help flags, help flag <name>, the 15 flag-section topics and the separator alias lists print mlr 6.24.0's bytes.

## Context

BL-425 ported the help about verbs, functions, keywords and colours, with the texts in `Snip.Miller.Help` (ADR-0269). The help about main flags answers not yet ported, exit 2. Upstream: `pkg/cli/flag_types.go` and `pkg/cli/option_parse.go` at v6.24.0 (BSD-2-Clause, ADR-0003).

Measured: `help flags` is 722 lines (40,046 bytes): each section's name in capitals, its introduction, then its flags with wrapped help. `help csv/tsv-only-flags` and the like print one section. `help flag --icsv nosuch` prints `--icsv:`, the unwrapped help, an empty line, `nosuch:` and `Not found.`, exit 0. `help list-separator-aliases` has 28 lines and `help list-separator-regex-aliases` 3; `MillerSeparatorNames` holds both lists.

Take flag names from `MillerFlagTable`, not a second list. ADR-0269 rules what happens at a flag snip has not ported (`MillerUnportedOptions`): a description stops there, exit 2; the names alone are printed. `help output-colorization` describes colours snip data does not write: it stays not yet ported until `-C` is.

## Acceptance criteria

- [x] Each section topic whose flags are all ported, `help flag` on ported and unknown names, and both separator alias lists match mlr 6.24.0 in MillerHelpDifferentialTests.
- [x] help flags, -g and a section with an unported flag print mlr's bytes up to that flag, then answer that it is not yet ported, exit 2, pinned by unit tests.
- [x] A unit test pins the whole flag text by the SHA-256 of what mlr -g writes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Help.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

- 2026-12-23: `touches` widened: `MillerMainFlagNames` and `MillerSeparatorNames` give the help the parser's own names; `MillerUnportedOptions` tells whether a run with a flag is refused; ADR-0269 records the rule.
- Measured on Windows and Linux: every byte is the same, and lines end in LF on both. `help flags` puts an empty line after each heading; a section alone does not. Descriptions wrap at 53 columns.
- `-g` stops at `--bz2in`, `help csv/tsv-only-flags` at `--no-auto-unsparsify`, `help file-format-flags` at `--dcf`, `help miscellaneous-flags` at `--errors-json`, `help output-colorization-flags` at `--always-color` and `help profiling-flags` at `--time`.

- `MillerRun.cs` added to `touches`: `MillerRun.Run` measured complexity 14 (limit 10) before this task, since the time zone and `--no-shell` changes met, so `Snip.Miller.UnitLibrary` failed its gate. The method is split; no other task in Doing names the file.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 56131946 e2d3b868 491e00a9 84305944.
- 2026-12-23: Doing -> Done. The help about main flags matches mlr 6.24.0 up to the first unported flag; follow-up BL-699.
