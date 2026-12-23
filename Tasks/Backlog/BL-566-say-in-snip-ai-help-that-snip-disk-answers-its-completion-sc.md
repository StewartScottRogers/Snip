---
id: BL-566
title: Say in snip --ai-help that snip disk answers its completion scripts
priority: High
assignee: Claude
pipeline: docs
depends-on: [BL-278, BL-283]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-566 — Say in snip --ai-help that snip disk answers its completion scripts

## Goal

`snip --ai-help` lists `__complete` as working, not as "not yet ported".

## Context

BL-283 ported cobra's hidden `__complete` and `__completeNoDesc`, but `GduAiHelp.cs` belonged to BL-278, in progress at the same time, so its "Not yet ported" paragraph still ends with "and the scripts' hidden `__complete` command". Until this lands that sentence is false.

## Acceptance criteria

- [ ] The "Not yet ported" paragraph of `GduAiHelp` no longer names `__complete`.
- [ ] The line on `snip disk completion` says the scripts are answered by `snip disk __complete` and that they complete the command name `gdu`.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-22: Created.
