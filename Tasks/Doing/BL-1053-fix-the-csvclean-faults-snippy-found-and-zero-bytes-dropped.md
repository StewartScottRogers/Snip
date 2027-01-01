---
id: BL-1053
title: Fix the csvclean faults Snippy found, and zero bytes dropped by csvcut and csvformat
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit]
requirement: none
created: 2027-01-01
completed:
---
# BL-1053 — Fix the csvclean faults Snippy found, and zero bytes dropped by csvcut and csvformat

## Goal

`snip csv csvclean`, `csvcut` and `csvformat` answer as csvkit 2.2.0 does for the cases below.

## Context

Snippy's bug message of 2027-01-01, seen with preview.6 on Windows, not compared with csvkit there. `wrapped.csv` is
`"id,note,n\n1,call\nback,2\n3,ok,4\n"`, `h.csv` is `"title\na,b\n1,2\n"`.

1. `csvclean --join-short-rows --length-mismatch wrapped.csv` (also `-a`) prints `ValueError: list.remove(x): x not in
   list`, exit 1.
2. `csvclean --join-short-rows wrapped.csv` prints the row `1,call` and then the joined row as well.
3. `csvclean -H --length-mismatch h.csv` answers as without `-H`.
4. `csvcut` and `csvformat` drop zero bytes from values without a word.

csvkit has no release binary. Its 2.2.0 source (licence recorded) is the reference; measure a pinned
`csvkit==2.2.0` in a virtual environment under the task's scratch folder where Python is available. Where csvkit does the
same, that is the behaviour to keep (ADR-0002): record it and tell Snippy.

## Acceptance criteria

- [ ] For each of the four, Notes record what csvkit 2.2.0 answers and how that was found.
- [ ] A test pins each of the four to csvkit 2.2.0's answer.
- [ ] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.

## Notes

- Stopped here, 2027-01-01. Tests on `subagent/BL-1053` (a6ab50b6), not merged; Integration passed, CI not yet seen to
  pass. Next: merge when it passes, tick and close. Gap pull request 16 also waits for its CI.

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 3b6b1c2a 856fcf98 1fd5de8c.
