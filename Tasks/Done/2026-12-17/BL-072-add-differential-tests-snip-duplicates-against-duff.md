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
completed: 2026-12-17
---
# BL-072 — Add differential tests: snip duplicates against duff

## Goal

snip duplicates has differential cases against duff 0.5.2 in Conformance/Duff, run by the conformance harness like Conformance/Fd.

## Context

ADR-0032: duff publishes no binary, so Set-DifferentialEnvironment.ps1 reports it missing and these cases end Inconclusive until a duff 0.5.2 binary exists. Model the project on Conformance/Fd/Snip.Conformance.Fd.IntegrationTests (BL-012). Fixtures must give the same answer on every platform (no symlinks or hard links outside an OSCondition test).

## Acceptance criteria

- [x] Conformance/Duff/Snip.Conformance.Duff.IntegrationTests exists, is in Snip.slnx, and holds at least one case per duff option group (-r, -a, -e, -f, -t, -d, -z, -0, -h, -v, an unknown option).
- [x] Each case ends Inconclusive with no duff binary, and compares exit code, stdout and stderr byte for byte when one is present.

## Notes

- Added Conformance/Duff/Snip.Conformance.Duff.IntegrationTests (DuffDifferentialTests, 30 cases: no option, -r, -a, -e, -f, -t, -d, -z, -0 with operands and stdin, stdin names, -h, -v, unknown options, missing -d argument, missing file), modelled on the fd project, and its Snip.slnx line. With no duff binary every case ends Inconclusive (measured: 30 skipped); with SNIP_UPSTREAM_DUFF set the harness compares exit code, stdout and stderr byte for byte.
- Choice: duff lists files in the order it meets them and a recursive walk follows directory order, which differs by file system, so every case names files as operands in a fixed order and each directory a -r case walks holds one file. No links in the fixture, so the answer is platform-neutral. No KnownDifferences line needed (none measurable without a binary).
- Pipeline feature run directly: test-only project, no production code, so no port-architect plan or Measure-CodeQuality run. Build clean, fast tests green.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7739592f 4641c5b0.
- 2026-12-17: Doing -> Done. snip duplicates has 30 differential cases against duff 0.5.2, Inconclusive until a duff binary exists
