---
id: BL-170
title: Port Miller's reshape verbs into Snip.Miller.Verbs.Reshape
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Reshape.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-170 — Port Miller's reshape verbs into Snip.Miller.Verbs.Reshape

## Goal

Snip.Miller.Verbs.Reshape implements reshape, nest, unsparsify, fill-down, fill-empty, sec2gmt as record transformers, each parsing its own flags and producing mlr 6.24.0's records and messages.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate the matching files of pkg/transformers. Each verb is its own file implementing the record-transformer contract of Snip.Miller.Records (one project reference, no other Miller part), with a parser for its flags (mlr help verb <name> lists them) and a registration entry the wiring task can enumerate. Flag errors print as Miller does, e.g. mlr head: could not scan flag "x" argument "x" as int and mlr sort: option "-q" not recognized (Miller.md, Errors).

## Acceptance criteria

- [ ] Each of reshape, nest, unsparsify, fill-down, fill-empty, sec2gmt accepts every flag mlr help verb <name> lists for it in 6.24.0, and its output records for a unit-test fixture match the pinned binary's, measured and pinned per verb.
- [ ] Each verb's flag errors give mlr 6.24.0's exact message, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Reshape.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 81e7338a 5ac46e50 721f776f.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 81e7338a 5ac46e50 721f776f.
