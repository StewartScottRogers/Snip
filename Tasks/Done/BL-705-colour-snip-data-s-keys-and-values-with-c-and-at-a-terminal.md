---
id: BL-705
title: Colour snip data's keys and values with -C and at a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-704]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitTests/MillerAiHelpTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutputColours.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerVerbColours.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRunSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpTopics.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerTerminalOutputTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerOutputColoursTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonText.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.Formats.UnitTests/Json/JsonTextTests.cs, Original/Miller/Snip.Miller.Records.UnitLibrary, Original/Miller/Snip.Miller.Records.UnitTests, Original/Miller/Snip.Miller.Options.UnitLibrary, Original/Miller/Snip.Miller.Options.UnitTests, Original/Miller/Snip.Miller.Help.UnitLibrary, Original/Miller/Snip.Miller.Help.UnitTests, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Collections/MillerJsonEncoder.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Collections/JsonFunctionsTests.cs, Shared/StandardStreams/Snip.StandardStreams.UnitLibrary/ProcessStandardStreams.cs, Shared/StandardStreams/Snip.StandardStreams.UnitTests/MsysTerminalTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerColourDifferentialTests.cs, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0349-snip-data-s-colours-belong-to-the-run-and-a-callers-writer-gets-them-only-when-it-asks.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-705 — Colour snip data's keys and values with -C and at a terminal

## Goal

`snip data` colours keys and values as mlr 6.24.0 does: always with `-C`, never with `-M`, and otherwise only at a terminal.

## Context

Planned in BL-426. Today `-C` answers not yet ported; `MLR_ALWAYS_COLOR`, `MLR_KEY_COLOR` and `MLR_VALUE_COLOR` are not read, and output to a terminal is plain. Colours go through the key and value seam BL-709 puts in the writers, so no writer changes here.

Measured with mlr 6.24.0 (ESC written `^[`):

- `mlr -C cat p`: a key is `^[[1m^[[4ma^[[0m` (bold, underline), a value `1^[[0m` (no start, but the reset). An empty value is the reset alone. In a console, plain `mlr cat p` shows bold, underlined keys; `-M` shows none.
- Coloured: DKVP, CSV, CSV-lite, TSV, JSON, JSON Lines, XTAB, PPRINT (barred, right-aligned and heterogeneous too), box, Markdown, USV and DCF. Not coloured: NIDX and YAML.
- The escapes are outside CSV's and JSON's quotes, `^[[1m^[[4m"a"^[[0m`, and are not counted in PPRINT's or XTAB's padding. In JSON every scalar inside maps and arrays is coloured, and `{}` is not.
- `--key-color red` is `^[[1;31m`, `--value-color 33` is `^[[1;38;5;33m`, `0` is `^[[0;30m`, `255` is `^[[1;38;5;255m`, `plain` is nothing, `bold-red` is `^[[1m^[[1;31m`.
- `MLR_KEY_COLOR=blue` works; the flag wins over it; an unknown name in it is ignored, while `--key-color nosuch` is an error, exit 1 (already ported).
- `MLR_ALWAYS_COLOR=1` is `-C`. `NO_COLOR` and `MLR_NO_COLOR` win over that variable, but `-C` wins over them. The last of `-C` and `-M` wins.
- Also coloured with `-C`: `dump`, `emit`, `tee > file`, `emit > stderr` and the `tee` verb's file. `put -q -M 'tee > stdout, $*'` turns it off for that redirect, and `put -C` turns it on. `print` text is not coloured.
- `mlr -C help verb cat` prints the verb's name as `^[[1m^[[1;31mcat^[[0m`, and `help function strlen` the same. `sort --help` has no colour. Check first what BL-425's tasks have already done there.

## Acceptance criteria

- [x] `MillerColourDifferentialTests` compares `-C` with mlr byte for byte for each format above that snip writes, for each colour and variable case, and for the redirects.
- [x] With a fake terminal, unit tests pin colour by default, and none with `-M`, `NO_COLOR` or output that is not a terminal.
- [x] `-C` is gone from `MillerUnportedOptions`, and `snip --ai-help` names it and the variables as working.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-23: Widened `touches`. mlr also colours the JSON text of maps and arrays, which three libraries write (`Records`, `Dsl.Functions`, `Formats`), the names that head help texts (`Help`), and
  counts the colour flags of every verb for the whole run (`VerbWiring`). `StandardStreams` tells the process's own output from a caller's writer, so `MLR_ALWAYS_COLOR` does not colour the API and the MCP server. No other task in Doing names these files.
- 2026-12-23: Measured further than the Context says: `print` of a map is coloured with `-C`, and a redirect's `-M` or `-C` is not its own: the last flag counts for the whole run (ADR-0349). DCF is not ported, so it is not compared.
- 2026-12-23: `help output-colorization` prints its text now.
- 2026-12-23: Differential tests for Miller: Windows 2159 passed, 0 failed, 9 skipped. Linux 2156 passed, 3 failed, 9 skipped: the two `-I` cases of BL-811, and `print | "echo ..."`, which is BL-789; there the build from before this task crashed 25 times of 25, as this one did.
- 2026-12-23: Compared with mlr at a pseudo-terminal on Linux, output and files: 539 of 546 command lines the same. The others are `-l` (BL-697, three) and four where mlr lost the output of its own `| "cat"`, which it also does now and then without `-C`.
- 2026-12-23: Without colour nothing got slower: 500,000 CSV records, best of 10 alternated runs, before and after: to JSON 4.55 s and 3.96 s, to CSV 3.20 s and 3.07 s. The JSON writer alone: 140 ms and 129 ms for 100,000 records. The computer was busy, so read these as "no slower", not as faster.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 80e0cca6 2b2341e9 f4b7ad2f 45a3a303.
- 2026-12-24: Doing -> Done. snip data colours names, values and help as mlr 6.24.0, with -C, the variables and at a terminal; the colours belong to one run (ADR-0349).
