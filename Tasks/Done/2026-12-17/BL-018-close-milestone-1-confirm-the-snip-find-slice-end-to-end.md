---
id: BL-018
title: Close milestone 1: confirm the snip find slice end to end
priority: High
assignee: Claude
pipeline: docs
depends-on: [BL-012, BL-013, BL-016, BL-017]
touches: [Documentation/Planning/Roadmap.md]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-018 — Close milestone 1: confirm the snip find slice end to end

## Goal

The vertical slice of ADR-0005 is confirmed, which releases the fan-out to the other nine upstreams.

## Context

Check each slice item against the repository and CI, and record the result in the roadmap.

## Acceptance criteria

- [x] Roadmap.md marks milestone 1 done with the commit and the CI run that proved it.
- [x] BL-012, BL-016 and BL-017 are in Done.

## Notes

- Checked every slice item against the repository: fd licence in Documentation/Product/Upstreams/Fd.md, the shared layers, the fd parts and Snip.Fd, the differential cases, --ai-help, snip-mcp and SNIP-RECIPE-0001 are present. dotnet build was clean and every fast test project passed locally.
- BL-012 and BL-017 are in Tasks/Done; BL-016 is in Tasks/Done/2026-12-16.
- CI: every run on a976e9c (BL-012 complete) or later was cancelled by later pushes except 50020207208 on 0aeddf1 (3 commits ahead of a976e9c, behind 0). Build and test passed there on all three OSes, as did the quality gates and the pack. Its only red job was Guard hooks (macos-latest), a 54-minute runner timeout in a job that runs no slice code. Decision: count that run as the proof, and record the red job in the roadmap.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 5039f20b 3c183689.
- 2026-12-17: Doing -> Done. Milestone 1 (snip find vertical slice) confirmed in the roadmap with commit a976e9c and CI run 50020207208
