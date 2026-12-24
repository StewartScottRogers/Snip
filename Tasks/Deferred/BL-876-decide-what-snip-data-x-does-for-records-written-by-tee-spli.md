---
id: BL-876
title: Decide what snip data -x does for records written by tee, split and redirects
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-692]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring]
requirement: none
created: 2026-12-24
completed:
---
# BL-876 — Decide what snip data -x does for records written by tee, split and redirects

## Goal

It is decided, and recorded in an ADR, whether `snip data -x` acts on an error in a record that `tee`, `split` or a redirect writes.

## Context

BL-692 made `snip data -x` stop at the main output alone (ADR-0374). mlr 6.24.0 checks the records of `tee`, `split`, `tee > file` and `emit > file` too, but its own writer then waits for a channel nothing reads: with more than a few records it ends in Go's `all goroutines are asleep - deadlock!`, exit 2, and with one record in `mlr: error on end-of-stream close: exiting due to data error`, exit 1. snip writes `(error)` to the file and goes on.

## Acceptance criteria

- [ ] An ADR states what `-x` does for these outputs, with what mlr does measured, and a test shows it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

- Look at this again when a newer mlr is pinned: the deadlock is a defect there and may be gone.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
