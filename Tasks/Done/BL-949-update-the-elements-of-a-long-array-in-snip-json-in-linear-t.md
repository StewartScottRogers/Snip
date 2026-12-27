---
id: BL-949
title: Update the elements of a long array in snip json in linear time, as jq does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths/JqValueSetting.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths/JqPathModification.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths/JqPathEditing.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Paths/JqValueSettingTests.cs, Original/Jq/Snip.Jq.Json.UnitLibrary/Values, Original/Jq/Snip.Jq.Json.UnitLibrary/CLAUDE.md, Original/Jq/Snip.Jq.Json.UnitTests/Values, Original/Jq/Snip.Jq.Evaluator.UnitTests/Paths/JqPathEvaluatorTests.SharedValues.cs, Documentation/Planning/Decisions/ADR-0478-a-changed-jq-array-or-object-shares-what-did-not-change-with-the-one-it-came-from.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-949 — Update the elements of a long array in snip json in linear time, as jq does

## Goal

`snip json` updates every element of an array of 100,000 elements (`.[] |= . + 1`) in a few seconds at most, as jq-1.8.2 does, not in minutes.

## Context

Found in BL-302, and not caused by it. Measured on 2026-12-24 with native builds: `[range(N)] | .[] |= . + 1 | length` takes 0.65 s for
N = 10,000 and 9 to 11 s for N = 30,000, before and after BL-302, and more than 60 s for N = 100,000; jq-1.8.2 takes 0.1 s, 0.3 s and
0.9 s for 30,000, 100,000 and 300,000. Each step sets one path in a value that cannot change (`JqPathEditing.SetPath`,
`JqValueSetting`), and `JqArray` copies all its elements, so the time grows with the square of the length. jq changes an array in place when
nothing else refers to it: `JqPathModification` takes the state out while an update runs for that very reason. The same cost
is likely in `.[] += 1`, `map_values` and `reduce ... (.; .[$i] = ...)`; measure them.

## Acceptance criteria

- [x] `[range(100000)] | .[] |= . + 1 | length` with a Release build takes less than 5 s on an idle computer; the figures before and after are in Notes.
- [x] The time for 200,000 elements is at most three times that for 100,000, for `.[] |= f`, `.[] += 1` and `map_values(f)`.
- [x] The value an update started from is unchanged wherever the program still refers to it, shown by a unit test (`. as $a | .[] |= 0 | [$a, .]`).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

- `touches` widened: the fix is in `JqArray` and `JqObject` (`With`, ADR-0478), not in in-place updates. Objects had the same cost
  (`reduce` with `.[$k] = v`), so they are fixed too. No task in Doing named these files.
- Release build, 2026-12-26, computer shared with other lanes; seconds for N = 100,000 / 200,000. Before (from Context): `.[] |= . + 1`
  over 60 s at 100,000. After: `|=` 1.4 / 2.0, `+= 1` 0.9 / 1.2, `map_values` 1.4 / 1.8, `reduce` setting `.[$i]` 1.1 / 1.3,
  `reduce` setting object keys 2.2 / 3.7, then `|=` on that object 3.4 / 5.7. jq-1.8.2 at 100,000: 0.2 to 0.9.
- Found beside this: `+` still copies the whole left side (BL-977).

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: c9bcd48a 6af791fd 4b8028d8 820b28fd.
- 2026-12-26: Doing -> Done. snip json updates every element of a long array or large object in n log n time; no value the program refers to changes (ADR-0478).
