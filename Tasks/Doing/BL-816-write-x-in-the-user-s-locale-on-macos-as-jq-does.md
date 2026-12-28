---
id: BL-816
title: Write %x in the user's locale on macOS as jq does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary/JqAppleStrftime.cs, Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary/JqAppleStrptime.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-816 — Write %x in the user's locale on macOS as jq does

## Goal

On macOS, `snip json`'s `%x` and `%Ex` in `strftime` and `strptime` read and write the date as jq does in the user's locale.

## Context

Filed by BL-595. jq calls `setlocale`, and a Mac's terminal normally has `en_US.UTF-8` or another locale. Measured on macOS 26 with jq-1.8.2 in `en_US.UTF-8`: `1425599621|strftime("%x")` is `03/05/2015`, where snip writes the C locale's `03/05/15`; `%c`, `%X`, `%r` and the English names are as in the C locale. `"03/05/2015"|strptime("%x")` succeeds and `"03/05/15"` gives the year 15. ADR-0211 lists this under Known differences. Other languages also change the names of days and months; decide whether they belong here.

## Acceptance criteria

- [ ] With `LC_ALL=en_US.UTF-8` on macOS, `snip json` answers the programs above as jq does, by a unit test and a differential case.
- [ ] With `LC_ALL=C` nothing changes, and ADR-0211 states what is left.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 10d12060 53705073.
