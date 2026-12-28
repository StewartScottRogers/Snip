---
id: BL-996
title: Show the created time in snip list on Linux where eza does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza, Conformance/Eza]
requirement: none
created: 2026-12-27
completed:
---
# BL-996 — Show the created time in snip list on Linux where eza does

## Goal

snip list -U on Linux shows the birth time eza shows.

## Context

Snippy reported on 2026-12-28 (Snippy.Snip 0.1.0-preview.4, Linux container): `snip list -l -U <folder>` prints a dash in the created column. Not compared with eza. Measure the pinned eza on Linux first. eza is EUPL-1.2: never read its source. Any platform call uses the base class library only.

## Acceptance criteria

- [ ] The Notes give what eza shows where the file system records a birth time and where it does not; snip matches it, with a test, or the Notes say why it already does.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: e2e77c69.
