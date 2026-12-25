---
id: BL-797
title: Decide whether snip list lets C1 controls and raw attribute names reach the terminal as eza does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-588]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary, Original/Eza/Snip.Eza.Render.UnitTests, Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-797 — Decide whether snip list lets C1 controls and raw attribute names reach the terminal as eza does

## Goal

It is decided and recorded whether `snip list` stays as open as eza 0.23.5 to escape sequences hidden in file and attribute names, and the code does what was decided.

## Context

eza is EUPL-1.2: never read its source; measure the pinned binary. Found by BL-591 (ADR-0334), on Linux. `snip list` matches eza in both:

- C1 controls (U+0080 to U+009F) print raw in names, link targets and directory headings. U+009B starts an escape sequence on a terminal that honours C1 controls. Under `--hyperlink` they are percent-encoded.
- Extended attribute names under `-l@` print raw, ESC included, so a hostile attribute name can send a live sequence.

ADR-0002 asks for the upstream's bytes, so being stricter is a deliberate difference and needs its own ADR. BL-732 (`snip disk`) and BL-735 (`snip data`) ask the same question: read any decision made there first, and give the same answer unless there is a reason not to.

## Acceptance criteria

- [x] BL-732 holds this task's work and criteria.

## Notes

Merged into BL-732 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- An ADR records the decision for both cases, with its reason and how it fits with BL-732 and BL-735.
- Unit tests pin what is printed for U+0085, U+009B and U+009F in a name, a link target and a heading, and for ESC in an attribute name, at a terminal and not at one.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f6c59e68.
- 2026-12-24: Doing -> Done. Not built: merged into BL-732 (ADR-0395, BL-928).
