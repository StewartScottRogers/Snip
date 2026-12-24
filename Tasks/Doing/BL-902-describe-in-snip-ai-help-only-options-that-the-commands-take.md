---
id: BL-902
title: Describe in snip --ai-help only options that the commands take
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [CommandLine/Cli/Snip.Cli.UnitLibrary, CommandLine/Cli/Snip.Cli.UnitTests, CommandLine/Output/Snip.Output.UnitLibrary, CommandLine/Output/Snip.Output.UnitTests, Documentation/Product/Technical-Requirements.md]
requirement: none
created: 2026-12-24
completed:
---
# BL-902 — Describe in snip --ai-help only options that the commands take

## Goal

`snip --ai-help` describes only options that a command takes, so an agent that follows it gets no usage error.

## Context

Reported by Snippy for 0.1.0-preview.2 and seen again at 7997badd. `snip --ai-help output` says that `--output json` writes one JSON value per line. No command takes `--output`: `snip find`, `snip list` and `snip duplicates` refuse it with exit 2, and `snip --output json` is an unknown command. `CLAUDE.md` says that nothing is described as working before it does, and that Snip's own options are only `--help`, `--version` and `--ai-help` (ADR-0002: each subcommand takes its upstream's own options). `OutputFormatOption` and `JsonLineWriter` in `Snip.Output` (ADR-0021) were written for it.

Decided by Claude under Stewart's delegation: the help changes, not the commands. The `output` category names instead what each command really offers for a program that reads it: `snip search --json`, `snip disk -o-`, `snip csv csvjson`, `snip json`, `snip data --ojson`, NUL ends such as `find -0`, and that the others have text only. Check each by running it.

## Acceptance criteria

- [ ] No help text, README, requirement or project document says that a command takes `--output text|json`; ADR-0021 and ADR-0023 say what was decided.
- [ ] A test runs every example and option that `snip --ai-help` and each of its categories names and fails on one that is refused or not yet ported.
- [ ] Code that only this option used is removed, or Notes say who uses it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: fc5dbc01 918b1357 b191e7a3 8374a2f7.
