---
id: BL-1062
title: snip archive: read zip archives
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1061]
touches: [Original/Archive]
requirement: none
created: 2027-01-02
completed:
---
# BL-1062 — snip archive: read zip archives

## Goal

Zip archives are listed and written out as tar ones are.

## Context

Scope: Snippy ADR-0014 (Documentation/Planning/Decisions/ADR-0014-add-snip-archive.md on Snippy's master), stage 2 of ADR-0012. Stewart, 2027-01-02: "sign off snip diff and start archive". No release.

## Acceptance criteria

- [ ] `-t`, `-tv` and `-x -O` work on zip from a file and standard input.
- [ ] An encrypted member is refused with a clear message.

## Notes

## Log

- 2027-01-02: Created.
