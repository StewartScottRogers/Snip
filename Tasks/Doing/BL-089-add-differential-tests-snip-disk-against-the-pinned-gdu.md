---
id: BL-089
title: Add differential tests: snip disk against the pinned gdu
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Conformance/Gdu, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed:
---
# BL-089 — Add differential tests: snip disk against the pinned gdu

## Goal

Differential tests run snip disk and the pinned gdu 6.0.0 on the same fixtures and compare exit code, stdout and stderr byte for byte.

## Context

Model on Conformance/Fd/Snip.Conformance.Fd.IntegrationTests and the harness in Conformance/Harness; create Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests with the new-project skill and one line in Snip.slnx. Cases: the rows of Documentation/Product/Upstreams/Gdu.md's Listing and Errors tables. Pass --config-file pointing at an empty file to both, so the developer's own .gdu.yaml does not leak in. Avoid what depends on the platform: disk usage differs from apparent size on Linux and macOS (use -a), --top and --depth print absolute paths and errors print OS text (relative fixtures only, or a KnownDifferences.txt line, or per-platform tests). JSON export carries a timestamp: compare with -o only where the harness can mask it, or leave it to unit tests.

## Acceptance criteria

- [ ] Snip.Conformance.Gdu.IntegrationTests exists, in Snip.slnx, every test carrying TestCategory Integration.
- [ ] Each row of Gdu.md's Listing and Errors tables is a differential case and passes against the pinned gdu 6.0.0 (or is one line in KnownDifferences.txt with its reason).
- [ ] With no pinned binary present, the cases end Inconclusive, as the Fd cases do.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: c645ea70 c520789c c43e016b afa6a2f6.
