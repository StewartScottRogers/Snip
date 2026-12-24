---
id: BL-807
title: Match jq's Linux build on the last second strptime reads and on NaN on arm64
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary/JqGlibcStrptime.cs, Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary/JqGlibcStrftime.cs, Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary/JqGlibcCLibrary.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-807 — Match jq's Linux build on the last second strptime reads and on NaN on arm64

## Goal

On Linux, `snip json`'s date builtins answer the extreme values below as the pinned jq-1.8.2 does.

## Context

Filed by BL-595, which measured jq-linux-amd64 with `TZ=MST7` on programs no earlier task had tried. `"67768036191676799"|strptime("%s")` is `[-2147481749,11,31,16,59,59,3,364]`, where snip finds no match, because `JqGlibcStrptime` takes the seconds through a double. In `strftime("%F")` a year and month past an `int` lose one minus sign: `[2147485547,1e12]|strftime("%F")` should be measured on its own. NaN on Linux on arm64 was never measured; on Apple silicon it is the epoch and on x64 an error.

## Acceptance criteria

- [ ] Each program above answers as the pinned Linux jq, measured in a container, with a unit test.
- [ ] NaN is measured with `jq-linux-arm64`, matched, and recorded in ADR-0211.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
