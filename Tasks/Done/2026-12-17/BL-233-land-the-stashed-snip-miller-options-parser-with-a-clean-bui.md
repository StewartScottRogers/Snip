---
id: BL-233
title: Land the stashed Snip.Miller.Options parser with a clean build and passing gates
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary, Original/Miller/Snip.Miller.Options.UnitTests, Documentation/Planning/Decisions/ADR-0109-miller-options-parse-in-two-passes-through-injected-seams.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-233 — Land the stashed Snip.Miller.Options parser with a clean build and passing gates

## Goal

The stashed Snip.Miller.Options parser and its tests are committed, building cleanly and inside every quality gate, with ADR-0089.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/cli, pkg/climain) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. BL-167 ran out of turns after writing about 3,200 lines: the option records, flag tables, .mlrrc loader, verb scanner, command-line parser, their tests and ADR-0089. It was not recorded as built or tested. Finish what is there; checking each flag against mlr belongs to BL-234, and the verb chain, .mlrrc and error messages to BL-235. Environment lookup and file reads are injected functions, never Environment or File directly; do not change Snip.Command.Abstractions. If another lane has taken ADR number 0089, renumber this one.

## Acceptance criteria

- [x] The stashed Snip.Miller.Options sources and tests are committed, and every name and XML comment in them says what the code does.
- [x] An ADR under Documentation/Planning/Decisions records how Miller's main flags are parsed, with its row in that folder's README.md.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Options.UnitLibrary passes every gate.

## Notes

Split from BL-167.
Continues the stashed work of BL-167.
Restored the stash (70f2620c, BL-167) by its added files only; the stashed ADR-0079 clashed, so it is ADR-0109 now (0089 was taken too), and touches names that file.
Build clean as stashed; 116 Options tests pass; solution fast tests green (62 test assemblies); Measure-CodeQuality: 100% line, 100% branch, 299 members, worst CRAP 10, 0 failing.
Checked every XML summary against its code: the seams carry environment and file reads, no direct Environment or File use.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 6cf4e62e 7f31a970 8bc57e7a.
- 2026-12-17: Doing -> Done. Snip.Miller.Options parser committed, building clean, 100% coverage, ADR-0109
