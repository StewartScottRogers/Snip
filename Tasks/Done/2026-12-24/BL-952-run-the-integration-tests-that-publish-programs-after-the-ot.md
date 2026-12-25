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
completed: 2026-12-24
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

- [x] The projects that publish a program run in a step of their own after the other Integration tests, on all three platforms, and its outcome counts in the last step as the others' do.
- [x] Notes show, from the logs of a run on GitHub, that each Integration test ran exactly once: the number of tests for each assembly is the same as in run 51670636597, or the difference is explained.
- [x] Notes hold the job's length on Windows and Linux before and after, and how long `Snip.Mcp.IntegrationTests` took.
- [x] No time limit is raised, no retry is added and no test is skipped.
## Notes

**What changed.** A step before the tests splits `Snip.slnx` into two solution files in the runner's temporary folder, and the publishing part runs in a step of its own afterwards, one project at a time. The split
searches the sources of the Integration test projects, so a new project that publishes needs no list to be kept, and it fails the job unless each project is in exactly one part. Today 2 of 270 projects publish:
`Snip.Api.AotConsumer.IntegrationTests` and `Snip.Api.Debugging.IntegrationTests`. A project that starts `dotnet publish` in a way the search does not know still runs once, but beside the others.

**Each test ran once.** Run 51687542524 (by hand, on `feature/bl-952-probe`) against run 51670636597 (commit d1fb4642). Both have results for the same 20 assemblies, none twice, and 141 test projects started in each.
15 assemblies have the same count. The other 5 grew by 68 tests in all, on Windows (5147 to 5215) and Linux (5141 to 5209) alike, and each addition is in a commit between the two:

| Assembly | Before | After | Added by |
| --- | --- | --- | --- |
| `Snip.Conformance.Fzf` | 246 | 247 | 920a4ba9 |
| `Snip.Conformance.Gdu` | 487 | 507 | a123aa49 (20 cases) |
| `Snip.Conformance` | 6 | 14 | 920a4ba9 (8 cases) |
| `Snip.Conformance.Jq` | 265 | 303 | e9022cc9 (37 cases), 061e98d1 (one case split in two) |
| `Snip.Mcp` | 14 | 15 | 920a4ba9 |

No test failed on either platform. Not run: 5096 on Windows, where no upstream is installed, and 486 on Linux.

**Times.** "Before" is run 51670636597, then run 51675356159, which had no stalled MCP test.

| | Windows before | Windows after | Linux before | Linux after |
| --- | --- | --- | --- | --- |
| Whole job | 13 min 11 s, 11 min 23 s | 10 min 12 s | 15 min 6 s, 16 min 54 s | 21 min 16 s |
| Integration tests | 7 min 1 s (first run) | 1 min 13 s + 4 min 7 s | 11 min 25 s (first run) | 11 min 59 s + 4 min 37 s |
| `Snip.Mcp.IntegrationTests` | 2 min 59 s (1 failed), 14 s | 16 s | 15 s, 17 s | 23 s |
| `Snip.Api.AotConsumer` | 5 min 28 s, 4 min 52 s | 1 min 49 s | 5 min 24 s, 6 min 8 s | 2 min 31 s |
| `Snip.Api.Debugging` | 5 min 19 s, 4 min 15 s | 2 min 14 s | 4 min 23 s, 5 min 7 s | 2 min 3 s |

Linux takes some 4 to 6 minutes longer, because the Miller tests there take most of the first step and the publishing used to run beside them.

**One green run does not prove that the stalls are gone:** 10 of 14 runs were green before. What points that way: a project without Integration tests says so in 1.4 s (median) in the stalled Windows run, but
`Snip.Csvkit.Csvcut.UnitTests` went silent for 26 s and `Snip.Bat.Syntax.UnitTests` for 13 s while the publishes ran. Even the green run 51675356159 had silences of 7 to 17 s. The new run had none: its median is 0.8 s, and its
two slow ones (17 and 20 s) end inside a burst of the Miller tests' output, so their lines were probably only held back.

**Limits.** No limit was raised. The new step has 60 minutes, where these tests shared 120 with the others; on macOS they have needed up to 22 min 32 s. The macOS job of the new run was still queued when this was
written, so the change was not seen running there; it uses the same list of steps.

Nothing was filed, and no ADR was needed: the workflow's own comments say why.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 08545782 93089132 b351d7fe 237084c3.
- 2026-12-24: Doing -> Done. The Integration tests that publish programs run in a step of their own after the others; a run on GitHub ran every test once. One green run does not prove the stalls are gone.
