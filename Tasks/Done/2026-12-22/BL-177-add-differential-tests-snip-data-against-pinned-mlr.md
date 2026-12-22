---
id: BL-177
title: Add differential tests: snip data against pinned mlr
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Conformance/Miller, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed: 2026-12-21
---
# BL-177 — Add differential tests: snip data against pinned mlr

## Goal

Differential tests run snip data and the pinned mlr 6.24.0 on the same fixtures and compare exit code, stdout and stderr byte for byte.

## Context

Model on Conformance/Fd/Snip.Conformance.Fd.IntegrationTests and the harness in Conformance/Harness (SNIP_UPSTREAM_MILLER is already a known variable, see UpstreamEnvironmentTests). Create Conformance/Miller/Snip.Conformance.Miller.IntegrationTests with the new-project skill and one line in Snip.slnx. Cases: every row of the Runs and Errors tables in Documentation/Product/Upstreams/Miller.md, plus one case per ported verb. Set MLRRC=__none__ and MLR_NO_COLOR=true and clear TZ for both processes so the developer's settings do not leak in. File-open errors carry OS text that differs by platform: pin the Windows text under OSCondition and the others separately, or record a known difference. Run the harness on one case against the pinned binary first to confirm it starts mlr.

## Acceptance criteria

- [x] Snip.Conformance.Miller.IntegrationTests exists, in Snip.slnx, every test carrying TestCategory Integration.
- [x] Each row of Miller.md's Runs and Errors tables, and one case per ported verb, is a differential case and passes against the pinned mlr 6.24.0 (or is one line in KnownDifferences.txt with its reason).
- [x] With no pinned binary present, the cases end Inconclusive, as the Fd cases do.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Measured on Windows (mlr.exe) and in WSL Ubuntu (the Linux release): 159 of 160 cases pass on each; the other is the other platform's missing-file text.
- A wider ad hoc sweep of 144 command lines found four causes no task covered, filed as BL-466 (JSON `-0`), BL-467 (TSV data error line), BL-468 (`**`) and BL-469 (lexer error quoting), each with a KnownDifferences.txt line. The other differences found belong to BL-238 (null's type), BL-247 (sin) and BL-422 (case).
- A verb case also asserts mlr's exit code, so a mistyped command line in which both programs fail alike does not pass.

## Log

- 2026-12-17: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 58d3704b 7157bc2b c43e016b afa6a2f6.
- 2026-12-21: Doing -> Done. 160 differential cases run snip data against the pinned mlr 6.24.0 and pass on Windows and Linux
