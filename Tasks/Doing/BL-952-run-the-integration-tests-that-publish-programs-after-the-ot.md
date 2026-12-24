---
id: BL-952
title: Run the Integration tests that publish programs after the others in GitHub's workflow
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml]
requirement: none
created: 2026-12-24
completed:
---
# BL-952 — Run the Integration tests that publish programs after the others in GitHub's workflow

## Goal

On GitHub's runners no other Integration test runs beside a test that publishes a program, so a stalled runner no longer makes tests with a time limit fail.

## Context

Found by BL-947. `SnipMcp_CallsThatWriteTooMuch_AreStoppedAndTheNextCallIsAnswered` failed in 4 of 14 Windows runs of 2026-12-24, and each time its assembly ended 1 to 20 s
after `Snip.Api.AotConsumer.IntegrationTests`, which publishes with `PublishAot=true`. Both Miller failures of BL-939 fell in such a stall too. That the publish causes the stall is likely, not proven.
`Snip.Api.Debugging.IntegrationTests` runs as long and beside it. A failed Integration test holds up a merge to `master`, though the workflow stays green.

`.github/workflows/integration.yml` starts every test project at once in one `dotnet test`, on all three platforms from one list of steps. Its last step names the outcome of each test step, and the report reads every
`.trx` file in one directory.

## Acceptance criteria

- [ ] The projects that publish a program run in a step of their own after the other Integration tests, on all three platforms, and its outcome counts in the last step as the others' do.
- [ ] Notes show, from the logs of a run on GitHub, that each Integration test ran exactly once: the number of tests for each assembly is the same as in run 51670636597, or the difference is explained.
- [ ] Notes hold the job's length on Windows and Linux before and after, and how long `Snip.Mcp.IntegrationTests` took.
- [ ] No time limit is raised, no retry is added and no test is skipped.
## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 08545782 93089132 b351d7fe 237084c3.
