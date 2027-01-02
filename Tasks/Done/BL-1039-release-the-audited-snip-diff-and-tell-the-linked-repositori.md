---
id: BL-1039
title: Release the audited snip diff and tell the linked repositories
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1038]
touches: [Documentation/Planning]
lane: no
requirement: none
created: 2026-12-31
completed: 2027-01-01
---
# BL-1039 — Release the audited snip diff and tell the linked repositories

## Goal

A numbered release carries the audited `snip diff`, nuget.org lists it, and the linked repositories are told.

## Context

Stage 'release' of CLAUDE.md, 'New commands go one at a time'. Assigned to Stewart because a numbered release needs their
confirmation of the version. preview.8 carried `snip diff` before its audit. Recipes and sign-off follow in Snippy.

## Acceptance criteria

- [x] nuget.org lists the new version of `Snippy.Snip`, `Snippy.Snip.Api` and `Snippy.Snip.Mcp`.
- [x] A release message is sent to Snippy.

## Notes

- 2027-01-01: preview.11 was tagged with Stewart's approval (the one preview carrying the BL-1045 fix), which settles the version this
  task waited on, and it carries the audited diff. Reassigned to Claude to close it, at Snippy's request.

## Log

- 2026-12-31: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 2b7ea88a e16d764d.
- 2027-01-01: Doing -> Done. preview.11 carries the audited snip diff, is listed and announced.
