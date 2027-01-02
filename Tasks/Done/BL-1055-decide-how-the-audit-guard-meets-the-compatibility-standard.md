---
id: BL-1055
title: Decide how the audit guard meets the compatibility standard
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Documentation/Planning/Decisions]
requirement: none
created: 2027-01-01
completed: 2027-01-01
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

- [x] Stewart's decision is recorded, and the guard or an ADR says it.

## Notes

- 2027-01-01: Stewart approved the exception (ADR-0603). The guard is unchanged. Reassigned to Claude to record it.

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 67e6555b.
- 2027-01-01: Doing -> Done. Stewart approved the exception; ADR-0603 records it.
