---
id: BL-693
title: Name the pipe when a command stops reading snip data's records, as mlr does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-678]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-693 — Name the pipe when a command stops reading snip data's records, as mlr does

## Goal

A command that stops reading `tee -p` or `|` output gives mlr 6.24.0's whole message.

## Context

Found in BL-678 on Windows with 200,000 records into `tee -p "echo x" then nothing`. mlr: `mlr: error closing tee "| echo x":` then `write |1: The pipe is being closed.`, exit 1. snip gives the same without `write |1: `. With few records either program may end first, so the case varies from run to run; measure with many.

## Acceptance criteria

- [ ] The message matches mlr's on Windows and on Linux or macOS, measured with input larger than the pipe's buffer.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
