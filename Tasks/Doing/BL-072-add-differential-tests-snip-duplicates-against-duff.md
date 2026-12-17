---
id: BL-072
title: Add differential tests: snip duplicates against duff
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-071]
touches: [Conformance/Duff/Snip.Conformance.Duff.IntegrationTests, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed:
---
# BL-072 — Add differential tests: snip duplicates against duff

## Goal

snip duplicates has differential cases against duff 0.5.2 in Conformance/Duff, run by the conformance harness like Conformance/Fd.

## Context

ADR-0032: duff publishes no binary, so Set-DifferentialEnvironment.ps1 reports it missing and these cases end Inconclusive until a duff 0.5.2 binary exists. Model the project on Conformance/Fd/Snip.Conformance.Fd.IntegrationTests (BL-012). Fixtures must give the same answer on every platform (no symlinks or hard links outside an OSCondition test).

## Acceptance criteria

- [ ] Conformance/Duff/Snip.Conformance.Duff.IntegrationTests exists, is in Snip.slnx, and holds at least one case per duff option group (-r, -a, -e, -f, -t, -d, -z, -0, -h, -v, an unknown option).
- [ ] Each case ends Inconclusive with no duff binary, and compares exit code, stdout and stderr byte for byte when one is present.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7739592f 4641c5b0.
