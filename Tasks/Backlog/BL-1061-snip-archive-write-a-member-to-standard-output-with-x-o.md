---
id: BL-1061
title: snip archive: write a member to standard output with -x -O
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1060]
touches: [Original/Archive]
requirement: none
created: 2027-01-02
completed:
---
# BL-1061 — snip archive: write a member to standard output with -x -O

## Goal

`-x -O` writes the chosen members to standard output.

## Context

Scope: Snippy ADR-0014 (Documentation/Planning/Decisions/ADR-0014-add-snip-archive.md on Snippy's master), stage 2 of ADR-0012. Stewart, 2027-01-02: "sign off snip diff and start archive". No release.

## Acceptance criteria

- [ ] `-x -O` gives a member's bytes unchanged, streamed; `-x` without `-O` writes nothing and is refused.

## Notes

## Log

- 2027-01-02: Created.
