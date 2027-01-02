---
id: BL-1048
title: Close GF-0004: snip json answers jq's --run-tests with 'not yet ported' (on linux)
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Snip.Jq.UnitLibrary, Snip.Jq.UnitTests, Documentation/Planning/Decisions]
requirement: none
created: 2027-01-01
completed: 2027-01-01
---
# BL-1048 — Close GF-0004: snip json answers jq's --run-tests with 'not yet ported' (on linux)

## Goal

Snip behaves as jq jq-1.8.2 does for every item of gap finding GF-0004 (snip json answers jq's --run-tests with 'not yet ported'), so a later gap analysis measures each of `options:jq:--run-tests` as `match`.

## Context

- Finding: GF-0004, filed by the gap analysis office.
- Area: options. Severity: High. Introduced in: not stated upstream.
- Platform: linux, measured against the jq jq-1.8.2 release binary by the gap-platforms workflow (.github/workflows/gap-platforms.yml). This gap is linux's own: Windows does not show it.
- Lanes test only on Windows, so a lane cannot see this gap pass locally. The proof is the gap-platforms workflow (run it on the branch: gh workflow run gap-platforms.yml -f ref=<branch>) or the CI job on linux passing a test that pins each item; write those tests platform-neutral or mark them for linux.
- Items: `options:jq:--run-tests`.
- Pinned upstream: jq jq-1.8.2 (UpstreamVersions.json); port from Original/ as the port pipeline does.
- Yardstick: the jq jq-1.8.2 release tarball (no options inventory names its documents yet).
- The gap closes only when a later gap analysis re-measures every item as `match`, never because this task reaches Done.

Evidence, copied from the finding:

Expected 'docs: a known option' (the jq manual documents '--run-tests [filename]', and src/main.c handles it). Actual: exit 2, 'snip json: --run-tests is not yet ported from jq.' Reproduce on linux: snip json --run-tests.

Suggestion, copied from the finding:

Port jq-1.8.2's test-file runner. Snip.Jq.Options.UnitLibrary already parses --run-tests and hands over the remaining arguments, so replace the NotYetPorted answer for JqParseOutcome.RunTests in Snip.Jq.UnitLibrary's JqCommand. The manual's --run-tests entry gives the input format. Measure the real binary before pinning its report text and exit code. Update JqAiHelp, which lists it as not yet ported, and keep --ai-help right for the options this changes (CLAUDE.md).

## Acceptance criteria

- [x] `options:jq:--run-tests`: Snip answers what jq jq-1.8.2 answers on linux, `docs: a known option`, so the item measures `match`.
- [x] The gap-platforms workflow run on the branch (or the CI job on linux) passes for the named items; lanes test only on Windows, so a green Windows run alone does not close this task.
- [x] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.
- [x] When an option is added or changed, `snip --ai-help` is kept right (CLAUDE.md).

## Notes

- 2027-01-01: Blocked on the computer, not the task. Microsoft Defender now quarantines
  `Snip.Csvkit.Sqlite.UnitLibrary.dll` in a Debug build too (BL-1045 saw only Release), so `Test-Affected.ps1` exits 4 at the
  solution build and `Integrate-Task.ps1` cannot pass. Nothing was worked around and no Defender setting was touched.
- The port is written and uncommitted in the lane's worktree (branch `subagent/BL-1048`): `JqTestSuite`, `JqTestFile`,
  `JqTestLines`, `JqTestProcessHost`, `JqTestUnsetOrigin`, `JqBuiltinSet`, `JqRunTestsTests`, ADR-0600, `--ai-help`.
  `Snip.Jq.UnitTests` 266 passed; `Snip.Jq.UnitLibrary` measured from those tests alone at 100% line and branch, no member
  over a gate. Against jq-1.8.2 on Windows, the only difference seen in the probe files is BL-1052's.
- Not run: the whole-solution build, the other test projects, the gap-platforms workflow, and anything on linux.
- To finish: run `Test-Affected.ps1` where the build passes, commit, integrate, then run gap-platforms on the pushed branch.
- `touches` also covers `Documentation/Planning/Decisions` (ADR-0600 and its index row).
- Stopped here, 2027-01-01. Code on `subagent/BL-1048` (2239d051), not merged; Integration passed, CI not yet seen to
  pass. The Defender fault that blocks it is BL-1045.

- 2027-01-01: merged. CI run 53182236545 (Windows, Linux, macOS) and Integration 53182236573 passed on the branch with the
  BL-1045 fix; gap-platforms run 53196266332 measures `options:jq:--run-tests` as `match` on linux.

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 3d5619e5 8b83e917 1fd5de8c c7f6ae5c.
- 2027-01-01: Doing -> Blocked. Defender quarantines Snip.Csvkit.Sqlite.UnitLibrary.dll in Debug builds too (BL-1045), so the required solution build cannot pass on this computer; the code is written and uncommitted in the lane worktree.
- 2027-01-01: Blocked -> Doing. Criteria at claim: 3d5619e5 8b83e917 1fd5de8c c7f6ae5c.
- 2027-01-01: Doing -> Done. snip json --run-tests runs jq's test files; measured match on linux.
