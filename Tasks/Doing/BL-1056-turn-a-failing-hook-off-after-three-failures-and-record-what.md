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
completed:
---
# BL-1056 — Turn a failing hook off after three failures, and record what each release was tested on

## Goal

The helper hooks meet points 3 and 4 of the compatibility standard.

## Context

Found in BL-1054. The format, whisper and start-up hooks read the off switch and have time limits, but do not turn themselves off
after three failures, and no release records the Claude Code versions the hooks and `snip-mcp` were tested on.

## Acceptance criteria

- [ ] A helper hook that failed three times in a row stays off until it changes or is reset, shown by `Test-HookCompatibility.ps1`.
- [ ] A release records what `snip-mcp` and the hooks were tested on.

## Notes

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 37d447d5 fec58d76.
