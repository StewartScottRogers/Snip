---
id: BL-172
title: Port Miller's join verb into Snip.Miller.Verbs.Join
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Verbs.Join.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Join.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-172 — Port Miller's join verb into Snip.Miller.Verbs.Join

## Goal

Snip.Miller.Verbs.Join implements join, paired and unpaired (--np, --ul, --ur), sorted (-s) and unsorted, with mlr 6.24.0's output order and messages.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate the join files of pkg/transformers. The left file (-f, with -i, --prepipe and the left-file format flags) is read through an injected record source (ADR-0075), so this library references only Snip.Miller.Records. Flags: every one mlr help verb join lists. Measure output order for unsorted and sorted modes with the pinned binary before pinning it.

## Acceptance criteria

- [ ] join accepts every flag mlr help verb join lists in 6.24.0, and paired, --np --ul and --np --ur runs on a unit-test fixture match the pinned binary's records and order.
- [ ] The sorted mode (-s) matches mlr 6.24.0 on unsorted input too, pinned by a unit test.
- [ ] Flag errors give mlr 6.24.0's exact messages, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Join.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: a1d680f0 dd01a9b3 f3db79f8 ce2b6a3e.
