---
id: BL-513
title: Run the pinned csvkit and duff in a container for the differential tests
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-157]
touches: [Sandbox/upstream-containers, Documentation/Planning/Decisions]
lane: no
requirement: none
created: 2026-12-22
completed:
---
# BL-513 — Run the pinned csvkit and duff in a container for the differential tests

## Goal

The differential tests for snip csv and snip duplicates run against csvkit 2.2.0 and duff 0.5.2 instead of ending Inconclusive.

## Context

Neither upstream publishes a binary (ADR-0015), so nothing sets SNIP_UPSTREAM_CSVKIT or SNIP_UPSTREAM_DUFF. Run the existing test projects (Conformance/Csvkit, Conformance/Duff) inside a Linux container that has the .NET SDK `global.json` pins and both upstreams, so the harness starts them as ordinary child processes and needs no change. csvkit: a virtual environment with the versions ADR-0066 names (csvkit 2.2.0, agate 1.14.2, CPython 3.14). duff: built from its 0.5.2 source tag; its licence is recorded in Documentation/Product/Upstreams/Duff.md. The variables are the ones Set-DifferentialEnvironment.ps1 documents. The checkout is mounted read-only and copied inside, so Linux build output never lands in it. Stewart asked for this on 2026-12-22.

## Acceptance criteria

- [ ] `Sandbox/upstream-containers` holds a dockerfile pinning both upstream versions, and a script that builds the image and runs the csvkit and duff differential test projects in it.
- [ ] In the container `csvcut --version` reports 2.2.0 and `duff -v` reports 0.5.2.
- [ ] The run ends with no Inconclusive duff or csvkit case; each case that differs from the upstream is filed as a task naming its smallest command line.
- [ ] An ADR records the choice, including that results on Linux do not prove csvkit's Windows-only behaviour (BL-224).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: e7a854ed 60f2305c 9debbe5d d20ffd0a.
