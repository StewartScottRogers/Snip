---
id: BL-011
title: Build the differential harness in Snip.Conformance
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Conformance.UnitLibrary, Snip.Conformance.UnitTests, Conformance/Harness/Snip.Conformance.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-011 — Build the differential harness in Snip.Conformance

## Goal

Snip.Conformance runs a snip subcommand and its pinned upstream binary on one fixture and reports any byte or exit-code difference.

## Context

UpstreamVersions.json names each oracle; Set-DifferentialEnvironment locates the binaries. Process launch behind a seam for unit tests.

## Acceptance criteria

- [x] A fixture tree builder with controlled names, sizes and timestamps.
- [x] A comparer that reports exit code, stdout and stderr differences with a readable diff.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

- Added Snip.Conformance.IntegrationTests (and its Snip.slnx line) to `touches`: the class that starts real
  child processes can only be tested by Integration tests. No other task in Doing named either.
- Design (ADR-0008): both programs run as child processes through `IProcessRunner`, each on a freshly written
  fixture at the same path; `ChildProcessRunner` alone is excluded from coverage, with its reason.
- Measured: 38 unit tests and 6 Integration tests pass; Measure-CodeQuality.ps1 for Snip.Conformance.UnitLibrary
  gives 100% line, 100% branch, worst complexity 10, no failing member.
- Not yet run against a real pinned upstream: this machine has none at its pinned version (ripgrep is 15.1.0).
  The Integration tests use git in the upstream's place. BL-012 is the first run against fd.
- `KnownDifferences.txt` does not exist yet and the harness does not read it; BL-012 covers it.
- Tests are platform-neutral, with the Windows-only ones marked; only Windows was run here.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: c845b3c8 ee03b0aa c73dfc7b.
- 2026-12-16: Doing -> Done. Snip.Conformance runs snip and an upstream binary on identical fixtures and reports every exit code, stdout and stderr difference
