---
id: BL-002
title: Build Snip.Globset: gitignore-style glob matching
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Globset.UnitLibrary, Snip.Globset.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-002 — Build Snip.Globset: gitignore-style glob matching

## Goal

Snip.Globset matches paths against gitignore-style globs and globsets, as fd and ripgrep use them.

## Context

Shared layer (ADR-0004), built first and then kept stable. Over the BCL only; reference behaviour is ripgrep's globset crate (ripgrep 16.0.0). Note ADR-0003 before reading ripgrep source.

## Acceptance criteria

- [ ] Public API matches one glob or a set of globs against a relative path, with `*`, `**`, `?`, `[...]`, `{a,b}`, and case-insensitive mode.
- [ ] Unit tests cover each syntax element and its gitignore edge cases (leading `/`, trailing `/`, `**/` prefix).
- [ ] Measure-CodeQuality.ps1 passes for Snip.Globset.UnitLibrary.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: b0080c23 54f57c45 c83c5726.
