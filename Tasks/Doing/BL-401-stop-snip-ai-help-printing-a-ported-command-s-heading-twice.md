---
id: BL-401
title: Stop snip --ai-help printing a ported command's heading twice
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [CommandLine/Cli/Snip.Cli.UnitLibrary/AiHelpWriter.cs, CommandLine/Cli/Snip.Cli.UnitTests/AiHelpWriterTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-401 — Stop snip --ai-help printing a ported command's heading twice

## Goal

`snip --ai-help` prints each command's `## snip <name>` heading once.

## Context

BL-156 saw `## snip csv` twice in `snip --ai-help`, and the same happens for jq and duff: the writer prints a heading and the command's own AI help starts with one too. `CommandLine/Cli/Snip.Cli.UnitLibrary/AiHelpWriter.cs`. Decide whether the writer or each command owns the heading, and make every ported and not-yet-ported command consistent.

## Acceptance criteria

- [ ] A test runs `snip --ai-help` over every registered command and finds each `## snip <name>` heading exactly once.
- [ ] Snip.Cli stays at 100% line and branch coverage.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a39bbc0c 0fa8d8a8.
