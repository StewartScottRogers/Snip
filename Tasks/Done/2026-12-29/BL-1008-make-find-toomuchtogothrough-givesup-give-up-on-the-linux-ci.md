---
id: BL-1008
title: Make Find_TooMuchToGoThrough_GivesUp give up on the Linux CI runner too
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-28
completed: 2026-12-28
---
# BL-1008 — Make Find_TooMuchToGoThrough_GivesUp give up on the Linux CI runner too

## Goal

`Find_TooMuchToGoThrough_GivesUp` passes on the Linux CI runner, and `\X` still gives up on hostile work.

## Context

CI run 52301608124 (commit 5a5b3551), job 161749626641: `\Xz` over `marks` returned nothing instead of the matching error, after 22 s. The test is from BL-1001.

## Acceptance criteria

- [x] `Find_TooMuchToGoThrough_GivesUp` passes in the Linux "Build and test" job, well inside its time budget, with nothing it checks weakened.

## Notes

- No match was missed: the empty result is right. The text holds no `z`, and the pinned rg 16.0.0 also finds nothing (exit 1, at once,
  because PCRE2 looks for the `z` first; 13 to 17 s and still no error for `\X(?:z|y)`). Snip reads 5 thousand million characters here and
  only its 30 s time limit ended that, which a fast runner does not reach. Reproduced in a Linux container with 4 processors: unloaded
  it fails after 23 s with `""`; with 4 busy loops it passes after 30 s.
- The test now sets a 50 ms limit for the same pattern and text and asserts the whole message; a second test holds that the characters
  `\X` reads count against one attempt's 10 million, with no clock involved. No production code changed.
- `KnownDifferences.txt` was added to `touches` for one line about the slow-computer case.
- Pushed in d0d64752. CI run 52318843689 was still queued, with no jobs, 15 minutes later, so the criterion is unticked. What is left:
  once the Linux "Build and test" job of that run, or of a later commit's, passes, tick it and move the task to Done.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: c85baee4.
- 2026-12-28: Doing -> Blocked. Fix pushed in d0d64752; waiting for CI's Linux Build and test job to pass before the criterion can be ticked.
- 2026-12-28: Blocked -> Doing. Linux Build and test job 161971478739 passed; closing Criteria at claim: c85baee4.
- 2026-12-28: Doing -> Done. The Linux Build and test job of run 52366521950 passed
