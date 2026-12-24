---
id: BL-705
title: Colour snip data's keys and values with -C and at a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-704]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutputColours.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOptionsCopy.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.UnitTests/MillerOutputColoursTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerColourDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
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

- [ ] `MillerColourDifferentialTests` compares `-C` with mlr byte for byte for each format above that snip writes, for each colour and variable case, and for the redirects.
- [ ] With a fake terminal, unit tests pin colour by default, and none with `-M`, `NO_COLOR` or output that is not a terminal.
- [ ] `-C` is gone from `MillerUnportedOptions`, and `snip --ai-help` names it and the variables as working.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 80e0cca6 2b2341e9 f4b7ad2f 45a3a303.
