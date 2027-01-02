---
id: BL-1063
title: snip archive: compare with bsdtar 3.8 and prove every option has a test
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1062]
touches: [Original/Archive, Conformance, UpstreamVersions.json, Get-UpstreamBinaries.ps1, .github/integration]
requirement: none
created: 2027-01-02
completed:
---
# BL-1063 — snip archive: compare with bsdtar 3.8 and prove every option has a test

## Goal

The output is compared with bsdtar 3.8 (stage 3). The download in CI waits for Stewart's approval (ADR-0015).

## Context

Scope: Snippy ADR-0014 (Documentation/Planning/Decisions/ADR-0014-add-snip-archive.md on Snippy's master), stage 2 of ADR-0012. Stewart, 2027-01-02: "sign off snip diff and start archive". No release.

## Acceptance criteria

- [ ] bsdtar 3.8 is pinned by SHA-256 and differential tests compare exit code, stdout and stderr.
- [ ] Every reference run has closed or given input, a time limit and a memory limit.
- [ ] Every option has a test that would fail if it did nothing; line and branch coverage are full.

## Notes

## Log

- 2027-01-02: Created.
