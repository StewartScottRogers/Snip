---
id: BL-568
title: Say in snip --ai-help that snip disk answers its completion scripts
priority: High
assignee: Claude
pipeline: docs
depends-on: [BL-278, BL-283]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-568 — Say in snip --ai-help that snip disk answers its completion scripts

## Goal

`snip --ai-help` lists `__complete` as working, not as "not yet ported".

## Context

BL-283 ported cobra's hidden `__complete` and `__completeNoDesc`, but `GduAiHelp.cs` belonged to BL-278, in progress at the same time, so its "Not yet ported" paragraph still ends with "and the scripts' hidden `__complete` command". Until this lands that sentence is false.

## Acceptance criteria

- [x] The "Not yet ported" paragraph of `GduAiHelp` no longer names `__complete`.
- [x] The line on `snip disk completion` says the scripts are answered by `snip disk __complete` and that they complete the command name `gdu`.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Done with BL-278, which held `GduAiHelp.cs`. No test pinned the old text.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: d2f388a5 d9a67713 afa6a2f6.
- 2026-12-22: Doing -> Done. The AI help names __complete as what answers the scripts, no longer as not ported.
