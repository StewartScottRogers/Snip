---
id: BL-1039
title: Release the audited snip diff and tell the linked repositories
priority: Normal
assignee: Stewart
pipeline: direct
depends-on: [BL-1038]
touches: [Documentation/Planning]
lane: no
requirement: none
created: 2026-12-31
completed:
---
# BL-1039 — Release the audited snip diff and tell the linked repositories

## Goal

A numbered release carries the audited `snip diff`, nuget.org lists it, and the linked repositories are told.

## Context

Stage 'release' of CLAUDE.md, 'New commands go one at a time'. Assigned to Stewart because a numbered release needs their
confirmation of the version. preview.8 carried `snip diff` before its audit. Recipes and sign-off follow in Snippy.

## Acceptance criteria

- [ ] nuget.org lists the new version of `Snippy.Snip`, `Snippy.Snip.Api` and `Snippy.Snip.Mcp`.
- [ ] A release message is sent to Snippy.

## Notes

## Log

- 2026-12-31: Created.
