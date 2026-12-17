---
id: BL-013
title: Add snip --ai-help: Markdown help for AI agents
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-005, BL-028]
touches: [Snip.Cli.UnitLibrary, Snip.Cli.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-013 — Add snip --ai-help: Markdown help for AI agents

## Goal

`snip --ai-help` prints Markdown help an agent can act on, as `curl --ai-help` does in Curl.

## Context

Lists commands, their upstream, whether each is ported, exit codes and the --output contract. Content comes from each ISnipCommand, so a port never edits Snip.Cli.

## Acceptance criteria

- [x] `snip --ai-help` lists categories; `snip --ai-help all` prints everything.
- [x] A command not yet ported is marked so in the help.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

- 2026-12-16 (lane 7): sized before any edit; no code written. Two things are missing:
  - BL-028: ISnipCommand has no ported status and no help content, so Snip.Cli cannot mark an
    unported command or print a command's own help. The change is to a shared layer, so it is
    its own task.
  - BL-005: it defines the --output text|json contract this help describes. Describe what it
    built, not the sketch in Technical-Requirements.md.
- Plan for the next claim: `--ai-help` arm in SnipCli.Run, the text in its own class in
  Snip.Cli.UnitLibrary. No argument lists the categories: one per command (name, upstream,
  ported or not yet ported), plus `exit-codes` and `output`. `all` prints every section, a
  category name prints that one, an unknown category is SnipExitCodes.UsageError with a
  message on stderr. Read IsPorted and AiHelp through ISnipCommand. Add `--ai-help` to the
  usage text and tests to SnipCliTests.cs. The work fits one run in the two projects in touches.
- 2026-12-16 (lane 1): built as planned (pipeline feature, done directly: two small files in one
  project). `AiHelpWriter` in Snip.Cli.UnitLibrary writes the Markdown; `SnipCli.Run` dispatches
  `--ai-help`, and `snip --help` now has an Options list naming it. More than one category is a
  usage error, as an unknown one is. Decision recorded in ADR-0023. Measured: Snip.Cli.UnitLibrary
  100% line and branch, 0 failing members, worst CRAP 10. Solution build clean, fast tests green;
  `snip --ai-help` and `snip --ai-help all` checked through Snip.Console. Platform-neutral:
  tests compare with Environment.NewLine and touch no file system.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 621e1aca d9453566 c73dfc7b.
- 2026-12-16: Doing -> Backlog. Waiting on BL-028 (ISnipCommand ported status and agent help) and BL-005 (the --output contract the help describes); no code written
- 2026-12-16: Backlog -> Doing. Criteria at claim: 621e1aca d9453566 c73dfc7b.
- 2026-12-17: Doing -> Done. snip --ai-help lists categories with ported status; 'all' prints every section
