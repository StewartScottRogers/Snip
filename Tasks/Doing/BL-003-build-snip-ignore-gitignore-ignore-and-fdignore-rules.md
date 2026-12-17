---
id: BL-003
title: Build Snip.Ignore: .gitignore, .ignore and .fdignore rules
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-002]
touches: [Snip.Ignore.UnitLibrary, Snip.Ignore.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-003 — Build Snip.Ignore: .gitignore, .ignore and .fdignore rules

## Goal

Snip.Ignore decides whether a path is ignored, applying ignore files and hidden-file rules as fd and ripgrep do.

## Context

Shared layer (ADR-0004). Uses Snip.Globset. Reads files through an injected seam so units stay off the disk.

## Acceptance criteria

- [ ] Applies `.gitignore`, `.ignore`, `.fdignore`, `.rgignore`, `.git/info/exclude` and parent-directory files with git's precedence and negation (`!`).
- [ ] Hidden-file and `--no-ignore`-style switches are inputs, not globals.
- [ ] Unit tests cover precedence, negation and nesting; Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 3d67e3aa 29f3eb8b adb99b44.
