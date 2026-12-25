---
id: BL-772
title: Number no lines in piped snip view when only the config file asks for -n or -b
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/BatSettings.cs, Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Conformance/Bat]
requirement: none
created: 2026-12-23
completed:
---
# BL-772 — Number no lines in piped snip view when only the config file asks for -n or -b

## Goal

snip view piped writes a file as it is when -n or -b comes only from the config file or BAT_OPTS, as bat 0.27.0 does.

## Context

Measured on 2026-12-23 (BL-555): with a config file holding -n, bat a.txt piped to cat writes a and b without numbers, and snip view numbers them. bat's loop_through looks at -n and -b only on the command line (src/bin/bat/app.rs, MIT). BatSettings.LoopsThrough reads the merged options, so the parsed options must tell where the flag came from. At a terminal both number the lines.

## Acceptance criteria

- [ ] A unit test pins the piped output for -n and for -b, from the config file and from the command line, each against what bat was measured to write.
- [ ] A differential test compares snip view with the pinned bat for the config file case.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 4109ec65 b2532551 45a3a303.
