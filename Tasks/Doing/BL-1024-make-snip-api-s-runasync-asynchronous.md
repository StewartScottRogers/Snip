---
id: BL-1024
title: Make Snip.Api's RunAsync asynchronous
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-1023]
touches: [Hosts/Api/Snip.Api.UnitLibrary, Hosts/Api/Snip.Api.UnitTests]
requirement: none
created: 2026-12-29
completed:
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

- [ ] A test shows that `RunAsync` returns an unfinished task while the command is still running.
- [ ] A test runs several commands at once and each returns the result it returns alone.
- [ ] A cancelled call still ends with `OperationCanceledException`.
- [ ] The documentation of `RunAsync` says what the code does, and an ADR records the decision.
- [ ] The build is clean and the fast tests pass.

## Notes

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: b30fd224 42ef6fa6 839cb3fc 6f228e1d c46ca32a.
