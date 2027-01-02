---
id: BL-1057
title: Run the hook and MCP fault tests in CI, also daily on the newest Claude Code
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows]
requirement: none
created: 2027-01-01
completed:
---
# BL-1057 — Run the hook and MCP fault tests in CI, also daily on the newest Claude Code

## Goal

The fault tests of `snip-mcp` and the hooks run on every push and daily against the newest Claude Code (point 6).

## Context

Found in BL-1054. `.claude/hooks/Test-HookCompatibility.ps1` runs only by hand. It does not start Claude Code itself, so that a host
still starts is argued from exit codes and time limits, not shown. The shared test kit is AgentJig.Claude's, not built yet.

## Acceptance criteria

- [ ] CI runs `Test-HookCompatibility.ps1` on Windows, Linux and macOS.
- [ ] A daily run starts the newest Claude Code with the hooks and `snip-mcp` faulted, and it starts and carries on.

## Notes

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: dab4c689 b58c5592.
