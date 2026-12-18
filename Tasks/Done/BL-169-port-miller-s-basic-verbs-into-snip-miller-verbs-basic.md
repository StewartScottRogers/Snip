---
id: BL-169
title: Port Miller's basic verbs into Snip.Miller.Verbs.Basic
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-169 — Port Miller's basic verbs into Snip.Miller.Verbs.Basic

## Goal

Snip.Miller.Verbs.Basic implements cat, head, tail, cut, having-fields, label, rename, reorder, sort, uniq as record transformers, each parsing its own flags and producing mlr 6.24.0's records and messages.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate the matching files of pkg/transformers. Each verb is its own file implementing the record-transformer contract of Snip.Miller.Records (one project reference, no other Miller part), with a parser for its flags (mlr help verb <name> lists them) and a registration entry the wiring task can enumerate. Flag errors print as Miller does, e.g. mlr head: could not scan flag "x" argument "x" as int and mlr sort: option "-q" not recognized (Miller.md, Errors).

## Acceptance criteria

- [x] Each of cat, head, tail, cut, having-fields, label, rename, reorder, sort, uniq accepts every flag mlr help verb <name> lists for it in 6.24.0, and its output records for a unit-test fixture match the pinned binary's, measured and pinned per verb.
- [x] Each verb's flag errors give mlr 6.24.0's exact message, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Basic.UnitLibrary passes every gate.

## Notes

- Design: BasicVerbs.All lists each verb as a BasicVerb (name, measured --help text, BasicVerbParser). A parser takes the command line after the program name (bundled flags already split by Snip.Miller.Options) and the verb index, and answers a VerbParse: transformer and end index, help, or failure with the exact stderr text and exit code. The wiring task (BL-176) adapts it to MillerVerbScanner.
- Measured with mlr 6.24.0 (Windows x64): every verb's --help, its outputs on the fixtures in Snip.Miller.Verbs.Basic.UnitTests and its flag errors. head and tail print their usage on stderr before an unknown-option message.
- ADR-0124: head -n, tail -n and sort -c as the last word make mlr panic (exit 2); Snip gives the panic's first line and exit 2 without the goroutine trace. Regexes are .NET's with Go's error texts and replacement rules. sort uses Go's insertion sort up to twelve groups and a stable sort above; BL-273 ports pdqsort for ties past twelve.
- natsort (sort -t) translated from github.com/facette/natsort, BSD-3-Clause, recorded in the project CLAUDE.md. count-distinct (in uniq.go upstream) is left to Snip.Miller.Verbs.Stats.


## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: e8df94fa 5ac46e50 00262bb7.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: e8df94fa 5ac46e50 00262bb7.
- 2026-12-18: Doing -> Done. Snip.Miller.Verbs.Basic ports cat, head, tail, cut, having-fields, label, rename, reorder, sort and uniq with mlr 6.24.0's records, help and flag errors
