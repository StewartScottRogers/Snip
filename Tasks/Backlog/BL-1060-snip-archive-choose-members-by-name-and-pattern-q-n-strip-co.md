---
id: BL-1060
title: snip archive: choose members by name and pattern, -q, -n, --strip-components
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1059]
touches: [Original/Archive]
requirement: none
created: 2027-01-02
completed:
---
# BL-1060 — snip archive: choose members by name and pattern, -q, -n, --strip-components

## Goal

Members are chosen as bsdtar chooses them.

## Context

Scope: Snippy ADR-0014 (Documentation/Planning/Decisions/ADR-0014-add-snip-archive.md on Snippy's master), stage 2 of ADR-0012. Stewart, 2027-01-02: "sign off snip diff and start archive". No release.

## Acceptance criteria

- [ ] Operands, `--include`, `--exclude`, `-X`, `-T`, `--null`, `-q`, `-n` and `--strip-components` each have a test that fails if it did nothing.

## Notes

## Log

- 2027-01-02: Created.
