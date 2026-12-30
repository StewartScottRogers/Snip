---
id: BL-1024
title: Make Snip.Api's RunAsync asynchronous
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-1023]
touches: [Hosts/Api/Snip.Api.UnitLibrary, Hosts/Api/Snip.Api.UnitTests, Hosts/Api/Snip.Api/README.md]
requirement: none
created: 2026-12-29
completed: 2026-12-29
---
# BL-1024 — Make Snip.Api's RunAsync asynchronous

## Goal

`SnipClient.RunAsync` returns to its caller before the command has finished.

## Context

Snippy's report on Snippy.Snip.Api 0.1.0-preview.6 (message of 2026-12-29): the whole command runs on the calling thread
and a finished task is returned, so calls under `Task.WhenAll` run one after another and a UI thread blocks.
`Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs`. Running commands side by side must be safe: check for state the commands
share in the process (variables `data` assigns, the working directory, caches), and record the decision in an ADR.

## Acceptance criteria

- [x] A test shows that `RunAsync` returns an unfinished task while the command is still running.
- [x] A test runs several commands at once and each returns the result it returns alone.
- [x] A cancelled call still ends with `OperationCanceledException`.
- [x] The documentation of `RunAsync` says what the code does, and an ADR records the decision.
- [x] The build is clean and the fast tests pass.

## Notes

- `touches` widened by the package README, which is where its callers read what `RunAsync` does.
- Each call has a thread of its own (ADR-0588). No state shared between runs was found that needed changing. The working folder, environment, terminal and written files are the process's, and the documentation says so.
- Run beside the fast tests: the Api AOT consumer (41) and debugging (5) integration tests, and Miller's two test classes that use `SnipClient` (8 passed, 7 skipped).

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: b30fd224 42ef6fa6 839cb3fc 6f228e1d c46ca32a.
- 2026-12-29: Doing -> Done. SnipClient.RunAsync returns before the command has ended, and commands run side by side.
