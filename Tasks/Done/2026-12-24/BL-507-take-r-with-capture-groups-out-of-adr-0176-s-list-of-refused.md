---
id: BL-507
title: Take -r with capture groups out of ADR-0176's list of refused options
priority: Low
assignee: Claude
pipeline: docs
depends-on: [BL-486, BL-492]
touches: [Documentation/Planning/Decisions/ADR-0176-snip-search-applies-ripgrep-s-file-rules-itself-prints-each-file-whole-and-refuses-what-is-not-ported.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-507 — Take -r with capture groups out of ADR-0176's list of refused options

## Goal

ADR-0176 no longer says that `snip search` refuses `-r` with a group other than `$0`.

## Context

BL-486 ported capture groups in `-r`, but left the ADR alone because BL-492, in progress then, changes the same file. Check the rest of the list against `RipgrepUnportedOptions` at the same time.

## Acceptance criteria

- [x] BL-870 holds this task's work and criteria.

## Notes

Merged into BL-870 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- The refused options ADR-0176 lists are those in `RipgrepUnportedOptions`.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: c446e236.
- 2026-12-24: Doing -> Done. Not built: merged into BL-870 (ADR-0395, BL-928).
