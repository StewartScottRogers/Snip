---
id: BL-1023
title: Make every Snip.Api command honour the cancellation token
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Api/Snip.Api.UnitLibrary, Hosts/Api/Snip.Api.UnitTests, Original/Csvkit, Original/Duff, Original/Eza, Original/Ripgrep, Shared/Cancellation, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-29
completed: 2026-12-29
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

- [x] Tests in `Snip.Api.UnitTests` give an already-cancelled token to every command, and to `search` of standard input, and each throws `OperationCanceledException`.
- [x] For `csv`, `duplicates`, `list` and `search` of standard input, a test cancels after the command has started and the call ends with `OperationCanceledException` without reading the rest of its input.
- [x] A cancelled command leaves no file half rewritten.
- [x] The documentation of the `cancellationToken` parameter says what the code does, `fuzzy` included.
- [x] The build is clean and the fast tests pass.

## Notes

- `touches` widened by `Documentation/Planning/Decisions` for ADR-0587.
- `SnipClient` keeps the contract for every command (no run for a cancelled token, a throw after a cancelled run); csv, duplicates, list and search also stop their reads.
- `csv` with a file operand and `list --code` still return late when cancelled; the parameter documentation says so.
- Checked: Test-Affected (all 124 test projects) from PowerShell, and Measure-CodeQuality on the five changed libraries, 0 failing members. Under Git Bash one fuzzy test each in Snip.Api.UnitTests and Snip.Mcp.UnitTests fails, as walked paths come back with forward slashes there.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 77e68991 d53c74b9 63992e6b 818f7cf4 c46ca32a.
- 2026-12-29: Doing -> Done. SnipClient.RunAsync throws OperationCanceledException for every command when cancelled; csv, duplicates, list and search stop reading standard input.
