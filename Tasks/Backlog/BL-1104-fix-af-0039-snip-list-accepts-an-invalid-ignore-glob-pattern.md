---
id: BL-1104
title: Fix AF-0039: snip list accepts an invalid --ignore-glob pattern and lists everything where eza exits 3
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Sorting.UnitLibrary/IgnoreGlob.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1104 — Fix AF-0039: snip list accepts an invalid --ignore-glob pattern and lists everything where eza exits 3

## Goal

The defect the audit office reported as AF-0039 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0039 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Eza/Snip.Eza.Sorting.UnitLibrary/IgnoreGlob.cs:30`

Location: `Original/Eza/Snip.Eza.Sorting.UnitLibrary/IgnoreGlob.cs:30`

Against eza v0.23.5 (version checked by Set-DifferentialEnvironment.ps1), seed 944197 cases X175 and X187, reduced to -I '['. eza prints 'eza: Failed to parse glob pattern: Pattern syntax error near position 0: invalid range pattern' and exits 3 with nothing on stdout. snip lists the directory and exits 0. The same for a[, [a, [], [!], a|[, **x, a**b and ***. Parse only tokenizes and never refuses. Phase 2: no ADR or KnownDifferences.txt line for an invalid glob found.

Reproduction: the finding's reproduction runs an audit office tool, which a lane may not run; the audit office reruns it on the re-audit. Prove the fix with a test instead.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] A fast test fails on the code as the evidence above describes it and passes after the fix; Notes name the test.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
