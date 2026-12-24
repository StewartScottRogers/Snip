---
id: BL-821
title: Keep the ripgrep log comparison on several threads from failing by timing
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepLogDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-821 — Keep the ripgrep log comparison on several threads from failing by timing

## Goal

`Log_OnSeveralThreads_HasTheSameLines` fails only when `snip search` logs something rg 16.0.0 never logs, or leaves out something rg always logs.

## Context

Failed once on GitHub's Linux runner (run 51516476729, 92a6ff52) for `--trace hello src docs`, and passed in run 51508724151 an hour earlier. rg had logged `opened gitignore file: .../.gitignore` twice and snip once; all else that the message shows is alike. Concluded, not measured: rg's walker threads can each read the parent's ignore file before either has stored it, so the number of these lines depends on timing.

Measure first, on Linux with the pinned rg: run the test's command lines some hundred times on each side and list which lines vary in number. If rg's own output never varies, the difference is snip's and this becomes a port task.

## Acceptance criteria

- [ ] The measurement is under Notes: per command line, which lines vary in rg, which in snip, and over how many runs.
- [ ] The test allows a varying number only for the lines measured to vary in rg, and still fails when such a line is missing altogether, shown by a unit test of the comparison or by a deliberate change.
- [ ] The test passes 100 times in a row on Linux while the processor is loaded.

## Notes

- 2026-12-24: it failed again on GitHub's Linux runner (run 51529468111, 4fc2add4), for the same command line and with the same missing line: rg logged `opened gitignore file` twice, snip once. That is two failures in a row, so do not assume chance: snip may log it once every time.
- 2026-12-24 (BL-871): measured on Windows with rg 16.0.0 and `--trace hello src docs`: rg logged the line once in 60 of 100 runs and twice in 40; snip once in 30 of 30. So the number varies in rg itself. The test failed in both full runs of the project there, and passed alone.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f37c0c63 6a392d47 7dbece05.
