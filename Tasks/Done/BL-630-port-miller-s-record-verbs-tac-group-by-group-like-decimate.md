---
id: BL-630
title: Port Miller's record verbs: tac, group-by, group-like, decimate, gap, grep, repeat, skip-trivial-records and check
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Records.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRecordsVerbsDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerWriterSink.cs, Original/Miller/Snip.Miller.UnitTests/MillerOutputTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Documentation/Product/Upstreams/Miller.md, Documentation/Planning/Decisions/ADR-0256-miller-s-record-verbs-check-regexes-as-go-does-and-held-output-is-bounded.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-630 — Port Miller's record verbs: tac, group-by, group-like, decimate, gap, grep, repeat, skip-trivial-records and check

## Goal

The nine verbs that pass, drop, repeat or reorder whole records answer as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/transformers/{tac,group_by,group_like,decimate,gap,grep,repeat,skip_trivial_records}.go` and check's. Each verb is one file for its flags and one for its transformer, plus one line in `RecordsVerbCatalogue`.

- `grep` matches the record written as DKVP with `,` and `=` whatever the main options say, or as NIDX with `-a`; its regex is Go's (`mlr grep: invalid regex "(": error parsing regexp: missing closing ): ...`, exit 1).
- `check` writes `mlr: warning: empty-string key at filename (stdin) record number 1` to standard error and exits 0.
- `decimate -n 0` gives `mlr decimate: -n must be positive`, exit 1. `gap` emits an empty record, which each writer shows in its own way.
- Security: `repeat -f` takes its count from the data. Emit copies one at a time to the sink; never build a list of them.

## Acceptance criteria

- [x] For each of the nine verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerRecordsVerbsDifferentialTests`.
- [x] `gap -n` and `gap -g` match mlr with DKVP, CSV, JSON, PPRINT and XTAB output.
- [x] `check` on a record with an empty key matches mlr's standard error and exit code.
- [x] A unit test shows `repeat -f` with a count of 1,000,000,000 sends its first records to the sink before the last is made.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Records.UnitLibrary passes every gate.

## Notes

- `touches` widened to `MillerOutput` and `MillerWriterSink`: the run held all output of 500 input records, so `repeat -f` with a huge count filled memory although the verb streams (ADR-0256). No other task in Doing named them.
- Left to BL-657, because the verb contract cannot say it: mlr's `skip-trivial-records` also makes the CSV and TSV readers pass over blank lines, and `gap -n 0` exits 2.
- `decimate -n`, `gap -n` and `repeat -n` without a value panic in mlr, exit 2; the Go trace on standard error cannot match (ADR-0124), so they have no differential case; run by hand, `decimate`, `gap` and `repeat` give the same first line and exit code.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 836e3906 7855e03d ba92e1ec e7ce08de 3a8d0374.
- 2026-12-23: Doing -> Done. Nine verbs match mlr 6.24.0 in 99 differential cases; the quality gates pass. Two reader and exit code gaps are BL-657.
