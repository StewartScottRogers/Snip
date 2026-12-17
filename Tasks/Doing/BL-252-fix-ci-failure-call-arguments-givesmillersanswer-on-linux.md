---
id: BL-252
title: Fix CI failure Call_Arguments_GivesMillersAnswer on Linux
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary]
requirement: none
created: 2026-12-17
completed:
---
# BL-252 — Fix CI failure Call_Arguments_GivesMillersAnswer on Linux

## Goal

`Call_Arguments_GivesMillersAnswer` passes on Windows, Linux and macOS, so the `CI` workflow on the shift's branch is green again.

## Context

Filed by the dark factory's CI watch. `Call_Arguments_GivesMillersAnswer` failed on Linux in CI run 50102088097 (https://github.com/StewartScottRogers/Snip/actions/runs/50102088097). First failing commit: 62087856.

    Assertion failed. Expected strings to be equal.

Failing data rows: `Call_Arguments_GivesMillersAnswer ("cbrt","27","float 3")`, `Call_Arguments_GivesMillersAnswer ("acosh","2","float 1.3169578969248166")`.

Lanes test only on Windows, so reproduce with `gh run view 50102088097 --log-failed` and fix it platform-neutrally (CLAUDE.md, "Tests pass on Windows, Linux and macOS").

## Acceptance criteria

- [ ] `Call_Arguments_GivesMillersAnswer` passes locally, and the `CI` workflow passes on Windows, Linux and macOS for the commit that lands the fix.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: e0ba2bc7.
