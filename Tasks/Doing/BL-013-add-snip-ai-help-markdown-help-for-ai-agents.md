---
id: BL-013
title: Add snip --ai-help: Markdown help for AI agents
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Cli.UnitLibrary, Snip.Cli.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-013 — Add snip --ai-help: Markdown help for AI agents

## Goal

`snip --ai-help` prints Markdown help an agent can act on, as `curl --ai-help` does in Curl.

## Context

Lists commands, their upstream, whether each is ported, exit codes and the --output contract. Content comes from each ISnipCommand, so a port never edits Snip.Cli.

## Acceptance criteria

- [ ] `snip --ai-help` lists categories; `snip --ai-help all` prints everything.
- [ ] A command not yet ported is marked so in the help.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 621e1aca d9453566 c73dfc7b.
