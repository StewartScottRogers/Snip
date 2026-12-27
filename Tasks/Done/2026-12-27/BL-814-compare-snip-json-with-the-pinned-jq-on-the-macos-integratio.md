---
id: BL-814
title: Compare snip json with the pinned jq on the macOS Integration runner
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-804]
touches: [.github/integration/Install-PinnedUpstreams.ps1, .github/workflows/integration.yml, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0015-download-pinned-upstream-binaries.md, Documentation/Planning/Decisions/ADR-0211-jq-date-builtins-answer-as-each-platform-s-own-jq-build.md, Original/Miller/Snip.Miller.UnitTests/MillerPrepipeTests.cs, Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary/CLAUDE.md, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests/JqUnmeasuredAppleMktimeTests.cs, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests/JqAppleMktimeCornerTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-26
---
# BL-814 — Compare snip json with the pinned jq on the macOS Integration runner

## Goal

The macOS job of the Integration tests workflow compares `snip json` with the pinned jq-1.8.2 instead of ending those tests Inconclusive.

## Context

Filed by BL-595. Stewart approved on 2026-12-24 that the macOS Integration job downloads one more tool, the pinned jq. The approval covers jq only.

BL-595 measured jq's macOS date answers on a runner and corrected snip, and the date cases of `JqDifferentialTests` now run on macOS, but only where jq is installed. In that measuring run all date cases took 2 seconds. The SHA-256 of `jq-macos-arm64`, as GitHub gives it for the release asset, is 2d75340ba57a4b4b4c8708a21c2dc8e958a48aaa8bba13b27f77f6e4c0eca07e. Record it first, as the workflow does for fzf (ADR-0015).

## Acceptance criteria

- [x] In a run on GitHub, the macOS job's log shows jq-1.8.2 installed and the tests of `JqDifferentialTests` compared, not skipped, with the counts under Notes.
- [x] The `mktime` corners in `JqUnmeasuredAppleMktimeTests` are compared on macOS by a differential case, or corrected to what jq answers, and ADR-0211 says so.

## Notes

- 2026-12-24: BL-869 moved the downloads to `.github/integration/Install-PinnedUpstreams.ps1`, which macOS runs too. jq there is one more line under `'Darwin arm64'`: `jq = '<SHA-256>  jq-macos-arm64'`. Then say so in the workflow's comments and in ADR-0015's table.
- 2026-12-24: GitHub is short of macOS machines, and jobs wait for hours or are given up. Criterion 1 needs a run that really started there.
- 2026-12-26: `touches` widened to the differential tests, for criterion 2, and to the two ADRs. BL-870 names the whole decisions folder; the coordinating session lets both change it.
- 2026-12-26: The recorded SHA-256 equals GitHub's digest of the asset, the release's own `sha256sum.txt` and the hash of the downloaded file.
- 2026-12-26: Run in a Linux container that names itself `Darwin arm64`, the install script put jq in its folder with that hash. With a wrong one it refused jq before copying it, making it executable or running it, and exited 1. The step has `continue-on-error`, so the job then goes on without jq (ADR-0015).
- 2026-12-26: `DateBuiltins_OfTimesClocksSkip_MatchesJqOnMacOS` holds the `mktime` corners in real zones. New York's clocks skipped an hour on 1960-04-24, not on 1960-03-13 as in the unit test's made-up zone. When it has passed on a Mac, `JqUnmeasuredAppleMktimeTests`, its mention in the Dates library's `CLAUDE.md` and "Not measured" in ADR-0211 need changing: the answers are then measured.
- 2026-12-26: `Run_CommandWritesForEver_IsStoppedAsAFileIs` in `MillerPrepipeTests` failed three integrations in a row and passed both times it was run alone: it counted ten real seconds on a busy computer, as BL-878 had noted. It now uses the clock that stands still, as the tests beside it do, so only the record limit it is about can end it. `touches` widened to that file; no open task names it.
- 2026-12-26: The work is on `work/dark-factory` as of de33f26b, where all 124 test projects passed on Windows. Neither criterion is ticked: no macOS job has run it yet. To finish: open the macOS job of an Integration tests run on de33f26b or a later commit (run 52021869683 was waiting, and a newer push may replace it). Its install step must show jq, and its report `Snip.Conformance.Jq.IntegrationTests` compared: copy the counts here and tick criterion 1. For criterion 2 the six `DateBuiltins_OfTimesClocksSkip_MatchesJqOnMacOS` cases must pass; then change `JqUnmeasuredAppleMktimeTests`, the Dates library's `CLAUDE.md` and "Not measured" in ADR-0211 as noted above. A case that fails gives jq's answer to correct snip to.
- 2026-12-26: Measured in Integration run 52048632699 at 6325219d, job "Integration tests (macos-latest)": jq-1.8.2 installed; `Snip.Conformance.Jq.IntegrationTests` 307 passed, 0 failed, 18 skipped; all six `DateBuiltins_OfTimesClocksSkip_MatchesJqOnMacOS` cases passed. Criterion 1 is met. Left to do for criterion 2: change `JqUnmeasuredAppleMktimeTests`, the Dates library's `CLAUDE.md` and "Not measured" in ADR-0211, as noted above.
- 2026-12-26: Criterion 2 is met: ADR-0211 records the measurement, the unit tests are now `JqAppleMktimeCornerTests`, and the Dates library's `CLAUDE.md` and the differential test's comment name them. The criterion's `JqUnmeasuredAppleMktimeTests` is that class's old name. snip needed no change. .NET on Linux shows no daylight saving in `Asia/Pyongyang` or `America/Caracas` at the skipped half hour, so those two cases reach the branch where `mktime` fails.

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 3f5bffdf df882947.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 3f5bffdf df882947.
- 2026-12-26: Doing -> Blocked. The work is on work/dark-factory; both criteria wait for a macOS Integration job (GitHub's runners) to run a commit that holds it.
- 2026-12-26: Blocked -> Backlog. macOS has run it; only the unit test and document updates for criterion 2 are left
- 2026-12-26: Backlog -> Doing. Criteria at claim: 3f5bffdf df882947.
- 2026-12-26: Doing -> Done. snip json is compared with jq-1.8.2 on macOS, and the three mktime corners matched jq there.
