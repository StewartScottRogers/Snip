---
id: BL-028
title: Add ported status and agent help to ISnipCommand
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [CommandLine/Abstractions/Snip.Command.Abstractions.UnitLibrary/ISnipCommand.cs, CommandLine/Abstractions/Snip.Command.Abstractions.UnitTests/ISnipCommandTests.cs]
requirement: none
created: 2026-12-16
completed:
---
# BL-028 — Add ported status and agent help to ISnipCommand

## Goal

Every ISnipCommand can say whether it is ported and supply its own Markdown help for AI agents.

## Context

Found by BL-013 (`snip --ai-help`), which must mark unported commands and take each command's
help from the command itself, so a port never edits Snip.Cli. Today the interface has only
Name, Summary, Upstream and Run, and the one sign that a command is unported is that Run
calls NotYetPorted.Report, which a caller cannot see without running the command.

Add two members with default implementations, so the ten commands in `Original/` and the test
doubles in other projects compile unchanged:

- `bool IsPorted => false;` - true once Run does the upstream's work. The default is false so
  that nothing is described as working before it does.
- `string AiHelp => string.Empty;` - Markdown for the command's own section of the help: its
  options, exit codes and examples. Empty while it has none.

Callers read them through ISnipCommand: a default interface member is not visible on the
concrete type. BL-010 sets both for `snip find`; BL-013 and the MCP tool descriptions
(BL-015) are the readers.

## Acceptance criteria

- [ ] A test in Snip.Command.Abstractions.UnitTests shows a command that declares neither member has IsPorted false and an empty AiHelp.
- [ ] A test there shows a command that declares both returns its own values through ISnipCommand.
- [ ] `dotnet build` is clean with no change to any command in `Original/`.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Command.Abstractions.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 85e91bba 1a4d2b17 ac5ddecb 99111dda.
