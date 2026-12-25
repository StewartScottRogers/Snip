---
id: BL-168
title: Port Miller's record readers and writers into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-168 — Port Miller's record readers and writers into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes records in CSV, CSV-lite, TSV, JSON, JSON Lines, DKVP, NIDX, XTAB, PPRINT (plain and barred) and Markdown byte for byte as mlr 6.24.0 does.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate pkg/input and pkg/output for the formats in the Goal, with their separators (--ifs/--ofs/--ips/--ops/--irs/--ors, --repifs, --ifs-regex, named separators such as comma, tab, space, semicolon), CSV quoting rules (--quote-all, --lazy-quotes, implicit header, headerless output, ragged input, the header/data length mismatch error), JSON vertical vs single-line output (--jvstack, --jlistwrap), auto-flatten and unflatten with --flatsep, and comment handling (--pass-comments, --skip-comments). Reference Snip.Miller.Records for the value and record types (one project reference). Take bytes in and out through streams; no File access in units. YAML, DCF, recutils, USV/ASV, box and gen are planned by the follow-up task the wiring task files.

## Acceptance criteria

- [x] The work was done elsewhere: BL-180 to BL-187, all in `Done`.

## Notes

- Split for size before any code (lane 7): ten formats plus every flag is more than one run. BL-180 lays the seams (reader/writer interfaces, separators, comments) with DKVP and NIDX; BL-181 CSV and CSV-lite; BL-182 TSV; BL-183 JSON and JSON Lines; BL-184 XTAB; BL-185 PPRINT and Markdown; BL-186 auto-flatten/unflatten; BL-187 format lookup and the whole-library gate, last. Each format has its own subfolder so the siblings' touches are disjoint and can run in parallel after BL-180. BL-176 now depends on the new IDs.

Closed by BL-928 as already done elsewhere: BL-180 to BL-187.

The criteria before that, none of them ticked:

- Each format in the Goal reads and writes the fixtures of its unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary and pinned per format.
- The separator, quoting, header, ragged, JSON stacking, flatten and comment flags in Context each have a unit test with mlr 6.24.0's measured output.
- Malformed input gives Miller's messages (CSV header/data length mismatch, invalid JSON) as in Miller.md's Errors table, each pinned by a unit test.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 8e8a4ad4 4cfce1a8 189bd4ef 960668a0.
- 2026-12-17: Doing -> Deferred. Split into BL-180, BL-181, BL-182, BL-183, BL-184, BL-185, BL-186, BL-187
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 02a98ce3.
- 2026-12-24: Doing -> Done. No open work: done by BL-180 to BL-187 (ADR-0395, BL-928).
