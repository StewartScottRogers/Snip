---
id: BL-767
title: Run snip disk's terminal UI comparison with gdu on Linux too
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Gdu, Conformance/Harness/Snip.Conformance.PseudoTerminal.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-767 — Run snip disk's terminal UI comparison with gdu on Linux too

## Goal

The cases of `GduScreenDifferentialTests` also run on Linux.

## Context

BL-533 (ADR-0310) compares the two UIs in Windows pseudo-consoles only. `PtyDriver` and `ScriptPtySession` drive a program in a Linux pseudo-terminal for the fzf tests, but `PtyDriver` sends standard output to a file, where gdu then shows no UI, and gives no running session to press keys on. gdu is not installed in CI, so measure on a Linux computer.

## Acceptance criteria

- [x] On Linux with the pinned gdu every case of `GduScreenDifferentialTests` passes or names its known difference; without gdu it ends Inconclusive.
- [x] The fzf tests of `Conformance/Fzf` still pass on Linux.

## Notes

- Measured in a Linux container (.NET SDK 10.0.405 image) with the pinned gdu 6.0.0: the 37 cases of `GduScreenDifferentialTests` pass,
  with no screen difference to name; without `SNIP_UPSTREAM_GDU` all 37 end Inconclusive. The fzf tests there: 290 passed; the harness's
  own: 40 passed, 4 skipped. On Windows the 93 `*ScreenDifferentialTests` pass.
- Disk usage differs by system, so four waits name a size of each (ADR-0561). The `touches` were widened to the ADR and the two
  `CLAUDE.md` lines that said the comparison is Windows only; no task in Doing named them.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 7de74f79 ea20f51a.
- 2026-12-27: Doing -> Done. The 37 screen cases pass on Linux with the pinned gdu 6.0.0 and end Inconclusive without it; the fzf tests still pass.
