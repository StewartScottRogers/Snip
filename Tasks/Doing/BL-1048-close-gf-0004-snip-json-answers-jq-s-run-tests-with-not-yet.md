---
id: BL-1048
title: Close GF-0004: snip json answers jq's --run-tests with 'not yet ported' (on linux)
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Snip.Jq.UnitLibrary, Snip.Jq.UnitTests]
requirement: none
created: 2027-01-01
completed:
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

- [ ] `options:jq:--run-tests`: Snip answers what jq jq-1.8.2 answers on linux, `docs: a known option`, so the item measures `match`.
- [ ] The gap-platforms workflow run on the branch (or the CI job on linux) passes for the named items; lanes test only on Windows, so a green Windows run alone does not close this task.
- [ ] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.
- [ ] When an option is added or changed, `snip --ai-help` is kept right (CLAUDE.md).

## Notes

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 3d5619e5 8b83e917 1fd5de8c c7f6ae5c.
