---
id: BL-767
title: Run snip disk's terminal UI comparison with gdu on Linux too
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Gdu, Conformance/Harness/Snip.Conformance.PseudoTerminal.IntegrationTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-767 — Run snip disk's terminal UI comparison with gdu on Linux too

## Goal

The cases of `GduScreenDifferentialTests` also run on Linux.

## Context

BL-533 (ADR-0310) compares the two UIs in Windows pseudo-consoles only. `PtyDriver` and `ScriptPtySession` drive a program in a Linux pseudo-terminal for the fzf tests, but `PtyDriver` sends standard output to a file, where gdu then shows no UI, and gives no running session to press keys on. gdu is not installed in CI, so measure on a Linux computer.

## Acceptance criteria

- [ ] On Linux with the pinned gdu every case of `GduScreenDifferentialTests` passes or names its known difference; without gdu it ends Inconclusive.
- [ ] The fzf tests of `Conformance/Fzf` still pass on Linux.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 7de74f79 ea20f51a.
