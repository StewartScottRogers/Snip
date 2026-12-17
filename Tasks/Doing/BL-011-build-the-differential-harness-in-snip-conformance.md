---
id: BL-011
title: Build the differential harness in Snip.Conformance
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Conformance.UnitLibrary, Snip.Conformance.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-011 — Build the differential harness in Snip.Conformance

## Goal

Snip.Conformance runs a snip subcommand and its pinned upstream binary on one fixture and reports any byte or exit-code difference.

## Context

UpstreamVersions.json names each oracle; Set-DifferentialEnvironment locates the binaries. Process launch behind a seam for unit tests.

## Acceptance criteria

- [ ] A fixture tree builder with controlled names, sizes and timestamps.
- [ ] A comparer that reports exit code, stdout and stderr differences with a readable diff.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: c845b3c8 ee03b0aa c73dfc7b.
