---
id: BL-1058
title: Record libarchive's licence and write snip archive's scope and ADR
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Archive/SCOPE.md, Documentation/Planning/Decisions]
requirement: none
created: 2027-01-02
completed: 2027-01-02
---
# BL-1058 — Record libarchive's licence and write snip archive's scope and ADR

## Goal

libarchive's licence is recorded before its source is read, and Snip's scope of `snip archive` is written.

## Context

Scope: Snippy ADR-0014 (Documentation/Planning/Decisions/ADR-0014-add-snip-archive.md on Snippy's master), stage 2 of ADR-0012. Stewart, 2027-01-02: "sign off snip diff and start archive". No release.

## Acceptance criteria

- [x] `UpstreamVersions.json` or an ADR records libarchive's licence and the version ported.
- [x] `Original/Archive/SCOPE.md` says what is taken and each thing left out with why, including the manual's read-side options ADR-0014 does not name.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Doing. Criteria at claim: 42e56ef0 24abe54e.
- 2027-01-02: Doing -> Done. ADR-0604 and Original/Archive/SCOPE.md.
