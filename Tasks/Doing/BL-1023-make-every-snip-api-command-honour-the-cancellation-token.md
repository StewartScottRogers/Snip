---
id: BL-1023
title: Make every Snip.Api command honour the cancellation token
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Api/Snip.Api.UnitLibrary, Hosts/Api/Snip.Api.UnitTests, Original/Csvkit, Original/Duff, Original/Eza, Original/Ripgrep, Shared/Cancellation]
requirement: none
created: 2026-12-29
completed:
---
# BL-1023 — Make every Snip.Api command honour the cancellation token

## Goal

A cancelled token makes `SnipClient.RunAsync` throw `OperationCanceledException` for every command.

## Context

Snippy's reports on Snippy.Snip.Api 0.1.0-preview.6 (messages of 2026-12-29). With an already-cancelled token,
`csv`, `duplicates`, `list` and `search` of standard input (`["search", "a"]` with `"a\n"`) run to the end, while
`data`, `disk`, `find`, `fuzzy`, `json`, `view` and `search` of files throw. The XML documentation of
`Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs` leaves `fuzzy` out. See `Shared/Cancellation`.

## Acceptance criteria

- [ ] Tests in `Snip.Api.UnitTests` give an already-cancelled token to every command, and to `search` of standard input, and each throws `OperationCanceledException`.
- [ ] For `csv`, `duplicates`, `list` and `search` of standard input, a test cancels after the command has started and the call ends with `OperationCanceledException` without reading the rest of its input.
- [ ] A cancelled command leaves no file half rewritten.
- [ ] The documentation of the `cancellationToken` parameter says what the code does, `fuzzy` included.
- [ ] The build is clean and the fast tests pass.

## Notes

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 77e68991 d53c74b9 63992e6b 818f7cf4 c46ca32a.
