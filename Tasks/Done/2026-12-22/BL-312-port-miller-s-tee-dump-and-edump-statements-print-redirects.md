---
id: BL-312
title: Port Miller's tee, dump and edump statements, print redirects and put's main-writer flags
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-310]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests, Documentation/Planning/Decisions/ADR-0164-miller-dsl-redirects-write-through-file-pipe-and-record-writer-seams.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-312 — Port Miller's tee, dump and edump statements, print redirects and put's main-writer flags

## Goal

tee, dump and edump work, and print, emit and tee redirects (> >> |) write through an injected seam, with put's own writer flags such as --ojson as mlr 6.24.0 takes them.

## Context

Split from BL-175 for size (ADR-0150). Miller is BSD-2-Clause: translate mlr 6.24.0's pkg/dsl/cst and measure every output with the pinned binary (ADR-0002). Start from Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md; measured tests run whole programs through DslRun. Go: pkg/dsl/cst/tee.go, dump.go, print.go and pkg/output's file-output handlers. Redirect targets are files or pipes: put them behind a seam in DslVerbEnvironment so unit tests never touch the disk; a real file or child process belongs only in an integration test.

## Acceptance criteria

- [x] dump, edump and tee > file each have a unit test whose output was measured with the pinned mlr 6.24.0.
- [x] print > stderr, print > "file", print >> "file" and print | "command" go through the seam with mlr's text, pinned by unit tests.
- [x] put and filter take the main-writer flags mlr help verb put lists for redirected output (for example --ojson), measured.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

- Widened touches to the new ADR-0164 and its README row (a shared list file).
- Seams (ADR-0164): DslVerbEnvironment.Redirects holds IDslOutputFiles (> and >>), IDslOutputPipes (|) and IDslRecordWriters (put's main writer flags such as --ojson, and the record writers); the real ones belong to MillerCommand (BL-176). Go's handler logic (one handler per target, opened at first write, record writer at first record, closed at end of stream in compile order) lives in the evaluator. tee/emit > stdout|stderr buffer until end of stream and write through the new IDslTextOutput.WriteStandardOutputAheadOfRecords / WriteStandardError. Redirected emits (BL-311's leftover) are covered, with Go's redirected emittable split.
- Measured with mlr 6.24.0 over a scratch DKVP file: 65 new unit tests (586 -> 651; 5 "not yet ported" rows retired) in DslDumpAndTeeMeasuredTests, DslPrintRedirectMeasuredTests, DslEmitRedirectMeasuredTests, DslRedirectSeamTests (the last pins seam-only cases: a command that cannot start, a file that cannot be closed).
- Found: Snip.Miller.Formats' non-JSON writers throw on a map or array field, which tee and emitf hand them unflattened (mlr writes multi-line JSON). The test fake renders collections as JSON first; filed BL-397 for the writers.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4c6568af bfd2ec21 ca1a5444 7126d4c3.
- 2026-12-18: Doing -> Done. print, dump, edump, tee and emit redirects (> >> |, stdout, stderr) run through file, pipe and record-writer seams, and put/filter take main writer flags such as --ojson, measured against mlr 6.24.0
