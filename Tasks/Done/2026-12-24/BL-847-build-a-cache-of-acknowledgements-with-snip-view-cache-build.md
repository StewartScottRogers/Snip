---
id: BL-847
title: Build a cache of acknowledgements with snip view cache --build --acknowledgements
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/Cache, Original/Bat/Snip.Bat.UnitTests/Cache]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-847 — Build a cache of acknowledgements with snip view cache --build --acknowledgements

## Goal

snip view cache --build --acknowledgements also writes the licence notices found beside the source files, as bat 0.27.0 does.

## Context

Left out of BL-648 (ADR-0355), which answers it with "not yet ported" (exit 2). bat writes `acknowledgements.bin` (src/assets/build_assets/acknowledgements.rs at a1a7917). Decide what Snip does with the text: put it in `snip-assets.bin`, which needs a new format number, or refuse the option for good.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: refused with a message, and only somebody who hands out a cache of syntaxes needs it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- The option writes the notices and says so in bat's words, or an ADR says why it never will, pinned by a unit test.
- No file is written where SideEffectGate refuses it, pinned by a unit test.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): refused with a message, and only somebody who hands out a cache of syntaxes needs it.
