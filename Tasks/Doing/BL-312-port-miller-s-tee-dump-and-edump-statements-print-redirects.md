---
id: BL-312
title: Port Miller's tee, dump and edump statements, print redirects and put's main-writer flags
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-310]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-312 — Port Miller's tee, dump and edump statements, print redirects and put's main-writer flags

## Goal

tee, dump and edump work, and print, emit and tee redirects (> >> |) write through an injected seam, with put's own writer flags such as --ojson as mlr 6.24.0 takes them.

## Context

Split from BL-175 for size (ADR-0150). Miller is BSD-2-Clause: translate mlr 6.24.0's pkg/dsl/cst and measure every output with the pinned binary (ADR-0002). Start from Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md; measured tests run whole programs through DslRun. Go: pkg/dsl/cst/tee.go, dump.go, print.go and pkg/output's file-output handlers. Redirect targets are files or pipes: put them behind a seam in DslVerbEnvironment so unit tests never touch the disk; a real file or child process belongs only in an integration test.

## Acceptance criteria

- [ ] dump, edump and tee > file each have a unit test whose output was measured with the pinned mlr 6.24.0.
- [ ] print > stderr, print > "file", print >> "file" and print | "command" go through the seam with mlr's text, pinned by unit tests.
- [ ] put and filter take the main-writer flags mlr help verb put lists for redirected output (for example --ojson), measured.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4c6568af bfd2ec21 ca1a5444 7126d4c3.
