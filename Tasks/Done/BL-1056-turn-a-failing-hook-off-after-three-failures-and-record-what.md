---
id: BL-1056
title: Turn a failing hook off after three failures, and record what each release was tested on
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.claude/hooks, .github/workflows/release.yml]
requirement: none
created: 2027-01-01
completed: 2027-01-01
---
# BL-1056 — Turn a failing hook off after three failures, and record what each release was tested on

## Goal

The helper hooks meet points 3 and 4 of the compatibility standard.

## Context

Found in BL-1054. The format, whisper and start-up hooks read the off switch and have time limits, but do not turn themselves off
after three failures, and no release records the Claude Code versions the hooks and `snip-mcp` were tested on.

## Acceptance criteria

- [x] A helper hook that failed three times in a row stays off until it changes or is reset, shown by `Test-HookCompatibility.ps1`.
- [x] A release records what `snip-mcp` and the hooks were tested on.

## Notes

- 2027-01-01: the three-failure rule is in `.claude/hooks/ToolsOff.ps1`, shown by `Test-HookCompatibility.ps1` on the format
  hook; the whisper and start-up scripts use the same functions. The record is `Documentation/Planning/TestedOn.md`, kept by
  hand: the release workflow runs no Claude Code, so it writes nothing about it.

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 37d447d5 fec58d76.
- 2027-01-01: Doing -> Done. Three failures turn a helper off; TestedOn.md records what was tested.
