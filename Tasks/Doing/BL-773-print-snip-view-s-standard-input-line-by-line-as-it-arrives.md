---
id: BL-773
title: Print snip view's standard input line by line as it arrives
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-773 — Print snip view's standard input line by line as it arrives

## Goal

snip view prints each line of standard input when it arrives, as bat 0.27.0 does, so a pipe that never ends can be followed.

## Context

Measured on 2026-12-23 (BL-555): with a line written, a pause of a second and another line, bat -pp --color=always writes the first line before the second is there. snip view reads all of standard input first, so tail -f file | snip view shows nothing. bat still reads ahead to choose the syntax and to see whether the content is binary: measure how much.

## Acceptance criteria

- [ ] A unit test with an input that hands over one line at a time sees each line printed before the next is asked for.
- [ ] Cancelling the call while it waits for input ends the run.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 20d00b70 a9cd0fdc 45a3a303.
