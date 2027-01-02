---
id: BL-1055
title: Decide how the audit guard meets the compatibility standard
priority: Normal
assignee: Stewart
pipeline: direct
depends-on: []
touches: [.claude/hooks/guard-audit-paths.ps1]
requirement: none
created: 2027-01-01
completed:
---
# BL-1055 — Decide how the audit guard meets the compatibility standard

## Goal

Stewart has said whether the off switch and point 5 of the compatibility standard change the audit guard.

## Context

The guard is a safety check, so a change is Stewart's. Today, inside a dark factory lane only: it ignores the off switch; it refuses
every listed tool when its input cannot be read or no PowerShell is on PATH, where point 5 says a guard blocks only the risky action
and lets the user override. Outside a lane it does nothing. Recommended: leave it as it is and record that as the exception, since a
lane has no user to override it.

## Acceptance criteria

- [ ] Stewart's decision is recorded, and the guard or an ADR says it.

## Notes

## Log

- 2027-01-01: Created.
