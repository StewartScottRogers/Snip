---
id: BL-1054
title: Meet the compatibility standard: snip-mcp and our hooks never take their host down
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Mcp, .claude/hooks, .claude/settings.json]
requirement: none
created: 2027-01-01
completed:
---
# BL-1054 — Meet the compatibility standard: snip-mcp and our hooks never take their host down

## Goal

A fault in `snip-mcp` or in one of the repository's Claude Code hooks leaves the program hosting it working, and says which tool is off line and why.

## Context

Stewart approved ohreallymedia's `Standards/Compatibility.md` (commit 4c9629c) on 2027-01-01. Ours that plug into a host: `Hosts/Mcp`
(`snip-mcp`) and the hooks in `.claude/settings.json`. The shared test kit is AgentJig.Claude's, not built yet.

## Acceptance criteria

- [ ] Each of the standard's seven points is recorded, for `snip-mcp` and for each hook, as met, not applicable with why, or filed as a task.
- [ ] A fault injected into each (missing program, crash, hang) leaves the host starting and carrying on, shown by a test.

## Notes

- 2027-01-01, from the Chief of Staff (broadcast): point 3 names the off switch, `%LOCALAPPDATA%\darkfactory\tools-off`
  (without LOCALAPPDATA, `~/.local/share/darkfactory/tools-off`). Every tool of ours reads it.

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 87963291 9caf0bfe.
