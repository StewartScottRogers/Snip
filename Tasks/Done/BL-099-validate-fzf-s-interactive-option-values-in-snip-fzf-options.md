---
id: BL-099
title: Validate fzf's interactive option values in Snip.Fzf.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-076]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfValueChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitTests, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfArgumentReader.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionsParser.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfValueKind.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfKeyNames.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfBindingChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfColorChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfLayoutChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfPreviewWindowChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfSignChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfDisplayWidth.cs, Documentation/Planning/Decisions/ADR-0144-fzf-interactive-option-values-are-checked-by-translating-options-go.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-099 — Validate fzf's interactive option values in Snip.Fzf.Options

## Goal

Snip.Fzf.Options rejects every malformed interactive option value fzf 0.76.0 rejects, with fzf's exact message and exit code 2, so `snip fuzzy -f Q --color=zz` fails as fzf does.

## Context

BL-076 parsed every option fzf 0.76.0 takes and validated the headless values plus the simple ones (integers, --height, --min-height, --layout, --wrap, label positions, --id-nth, and --bind only for a missing `:`). The interactive grammars below are still kept as given in FzfOptions.InteractiveSettings without a check. Measured on the pinned binary (BL-076): `--color=zz` gives `invalid color specification: zz`; `--style=zz` `unsupported style preset: zz`; `--popup=zz` `invalid popup option: zz (expected: [center|top|bottom|left|right][,SIZE[%]][,SIZE[%]][,border-native])`; `--margin=zz` and `--padding=zz` `not a valid integer: zz`; `--border=zz` (and --list-border, --input-border, --preview-border, --header-border, --header-lines-border, --footer-border) `invalid border style (expected: rounded|sharp|bold|block|thinblock|double|dashed|horizontal|vertical|top|botto...` (measure the full line); `--info=zz` `invalid info style (expected: default|right|hidden|inline[-right][:PREFIX])`; `--preview-window=zz` `invalid preview window option: zz`; `--expect=zz` and `--bind=zz:accept` `unsupported key: zz`; `--bind=a:b,c` `unknown action: b`; `--walker=zz` `invalid walker option: zz`; `--listen=zz` `invalid listen port: zz`; `--gutter=zz` `gutter display width should be 1`; `--marker-multi-line=zz` `invalid total marker width: 2 (expected: 0, 3 or 6)`; `--walker-root a b` with no such directories `no directory specified` (needs a directory-exists seam). fzf is MIT: translate src/options.go at v0.76.0 (parseKeyChords, parseActionList, parseColor, parsePreviewWindow, parseBorder, parseInfoStyle, parseWalkerOpts, parseListenAddress), measuring each message on the pinned binary before pinning it. BCL only.

## Acceptance criteria

- [x] Each message listed under Context is pinned by a unit test in Snip.Fzf.Options.UnitTests, with a valid value of each grammar accepted.
- [x] --bind and --expect accept every key name and --bind every action fzf 0.76.0 documents (fzf --man), and reject others with fzf's messages.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary passes every gate.

## Notes

- Widened touches (2026-12-18) to new files in Snip.Fzf.Options (one grammar per file), FzfArgumentReader.cs, FzfOptionsParser.cs and FzfValueKind.cs (the --walker-root directory seam and the after-parse sign checks), and ADR-0144; no task in Doing touched them.
- Plan: translate fzf v0.76.0 src/options.go (MIT) per grammar, measuring every message on the pinned fzf.exe 0.76.0 first; ADR-0144 records it. Key names and actions checked against every name in `fzf --man` (152 keys, 149 actions, plain `toggle-bind` rejected by fzf too), each run through the pinned binary.
- Left for BL-300: validateOptions checks that combine options (spinner, scrollbar, inline borders, nth colour, adaptive height margins) and `--walker-root=DIR DIR2`.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 28ffaab0 064d3760 0908397c.
- 2026-12-18: Doing -> Done. snip fuzzy rejects malformed interactive option values (--color, --bind, --expect, --preview-window, borders, --style, --popup, --margin, --info, --walker, --walker-root, --listen, signs) with fzf 0.76.0's messages and exit 2
