---
id: BL-816
title: Write %x in the user's locale on macOS as jq does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-920, BL-995]
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests, Original/Jq/Snip.Jq.UnitLibrary/JqRun.cs, Original/Jq/Snip.Jq.UnitTests/JqCommandTests.cs, Shared/UserSettings, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0211-jq-date-builtins-answer-as-each-platform-s-own-jq-build.md, Documentation/Planning/Decisions/ADR-0440-an-mcp-call-reads-no-configuration-file-or-option-variable-of-the-upstreams.md]
requirement: none
created: 2026-12-23
completed: 2026-12-28
---
# BL-816 — Write %x in the user's locale on macOS as jq does

## Goal

On macOS, `snip json`'s `%x` and `%Ex` in `strftime` and `strptime` read and write the date as jq does in the user's locale.

## Context

Filed by BL-595. jq calls `setlocale`, and a Mac's terminal normally has `en_US.UTF-8` or another locale. Measured on macOS 26 with jq-1.8.2 in `en_US.UTF-8`: `1425599621|strftime("%x")` is `03/05/2015`, where snip writes the C locale's `03/05/15`; `%c`, `%X`, `%r` and the English names are as in the C locale. `"03/05/2015"|strptime("%x")` succeeds and `"03/05/15"` gives the year 15. ADR-0211 lists this under Known differences. Other languages also change the names of days and months; decide whether they belong here.

## Acceptance criteria

- [x] With `LC_ALL=en_US.UTF-8` on macOS, `snip json` answers the programs above as jq does, by a unit test and a differential case.
- [x] With `LC_ALL=C` nothing changes, and ADR-0211 states what is left.

## Notes

- `touches` widened (no other task in Doing names these): the locale reaches the two Apple files through `JqRun`, `JqDateBuiltins` and `JqAppleCLibrary`; `UserSettingsGate` now lists `LC_ALL`, `LC_TIME` and `LANG`, so an MCP call is in the C locale (ADR-0440 amended); tests and ADR-0211.
- Only `en_US.UTF-8` is taken on; other locales, other names of the English one and `%+` are unmeasured and stated in ADR-0211. No Mac here: the answers pinned are the measurements under Context, and the new differential case runs on the macOS Integration job.
- **Open: only the first criterion.** The code and the unit tests are done. To close: read the macOS Integration job of the run on the pushed commit and tick it if both rows of `DateBuiltins_InUnitedStatesEnglish_MatchesJqOnMacOS` passed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 10d12060 53705073.
- 2026-12-27: Doing -> Blocked. Code committed; CI's macOS Integration job has yet to run DateBuiltins_InUnitedStatesEnglish_MatchesJqOnMacOS. No Mac here: tick the first criterion from that run.
- 2026-12-27: Blocked -> Backlog. Stewart asked on 2026-12-27 to put the blocked tasks at the end of the backlog; still needs a macOS CI run
- 2026-12-28: Backlog -> Doing. The macOS job of run 52239487864 passed both rows Criteria at claim: 10d12060 53705073.
- 2026-12-28: Doing -> Done. Both macOS rows passed in run 52239487864
