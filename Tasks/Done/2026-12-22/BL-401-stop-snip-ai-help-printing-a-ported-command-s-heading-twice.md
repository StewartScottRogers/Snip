---
id: BL-401
title: Stop snip --ai-help printing a ported command's heading twice
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [CommandLine/Cli/Snip.Cli.UnitLibrary/AiHelpWriter.cs, CommandLine/Cli/Snip.Cli.UnitTests/AiHelpWriterTests.cs, Hosts/Snip/Snip.Console.UnitTests/AiHelpHeadingTests.cs, Documentation/Planning/Decisions/ADR-0208-a-command-s-ai-help-may-open-with-its-own-heading-which-replaces-snip-s.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-401 — Stop snip --ai-help printing a ported command's heading twice

## Goal

`snip --ai-help` prints each command's `## snip <name>` heading once.

## Context

BL-156 saw `## snip csv` twice in `snip --ai-help`, and the same happens for jq and duff: the writer prints a heading and the command's own AI help starts with one too. `CommandLine/Cli/Snip.Cli.UnitLibrary/AiHelpWriter.cs`. Decide whether the writer or each command owns the heading, and make every ported and not-yet-ported command consistent.

## Acceptance criteria

- [x] A test runs `snip --ai-help` over every registered command and finds each `## snip <name>` heading exactly once.
- [x] Snip.Cli stays at 100% line and branch coverage.

## Notes

- A heading the command writes wins, because it names the upstream version; the writer supplies one only when the command has none (ADR-0208).
- Widened `touches`: the every-registered-command test is in Snip.Console.UnitTests, which already reaches both Snip.Cli and the catalogue, and the decision has its ADR.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a39bbc0c 0fa8d8a8.
- 2026-12-22: Doing -> Done. snip --ai-help prints each command's heading once, keeping the upstream version the command names.
