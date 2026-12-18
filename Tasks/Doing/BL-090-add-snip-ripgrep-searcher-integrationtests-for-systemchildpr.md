---
id: BL-090
title: Add Snip.Ripgrep.Searcher.IntegrationTests for SystemChildProcessStarter
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-062]
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed:
---
## Goal

A new Snip.Ripgrep.Searcher.IntegrationTests project starts real child processes through `SystemChildProcessStarter` (Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing) and checks how it captures output, feeds standard input and reports start failures.

## Context

ADR-0039 keeps `SystemChildProcessStarter` out of coverage because only an Integration test may start a process (ADR-0008). Use the `new-project` skill. Every test carries `[TestCategory("Integration")]`, and it must pass on Windows, Linux and macOS: start the `dotnet` host, or a script that suits each platform, through an OSCondition.

## Acceptance criteria

- [ ] An Integration test shows that a command's standard output is read, and that a command given `StandardInputPath` reads that file on its standard input.
- [ ] An Integration test shows that a failing command's exit code and standard error come back through `CloseOutputAndWaitForExit` and `ReadStandardError`.
- [ ] An Integration test shows that a program that does not exist throws `ChildProcessStartException` with a message ending ` (os error 2)`.
- [ ] `dotnet test --filter "TestCategory=Integration"` passes for the new project, and the project is listed in Snip.slnx.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8a672861 472ea361 b87d76c6 51e34750.
