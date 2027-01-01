---
id: BL-1012
title: Report preview.5's blocked Snip.Csvkit.Sqlite to Microsoft as a false positive
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Documentation/Planning/Decisions/ADR-0578-a-numbered-release-is-tagged-only-after-defender-passes-its-windows-build.md]
requirement: none
created: 2026-12-28
completed: 2026-12-29
---
# BL-1012 — Report preview.5's blocked Snip.Csvkit.Sqlite to Microsoft as a false positive

## Goal

The record says that no false-positive report is sent for the blocked file of `v0.1.0-preview.5`.

## Context

ADR-0578. Submit the release asset `Snippy.Snip.win-x64.0.1.0-preview.5.nupkg` (SHA-256
`c81889c57a82d1609087f12dee027ef8eff9aebca265ae26ab93160f9523c2fa`), naming the file
`tools/net10.0/win-x64/Snip.Csvkit.Sqlite.UnitLibrary.dll` and the detection `Trojan:Win32/Wacatac.B!ml` (signatures 1.469.1.0).
Only Stewart sends it: it uploads a file to an outside service.

## Acceptance criteria

- [x] ADR-0578 says that no report is sent for `preview.5`, and whose decision that was.

## Notes

- Stewart decided not to send the report. The criterion read: "ADR-0578 says when the report was sent and what Microsoft
  answered." Reworded so that the task can be closed; no report was sent.
- Reassigned from Stewart to Claude for that reason: what is left is writing the decision down.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Deferred. Cancelled by Stewart on 2026-12-29: no report to Microsoft
- 2026-12-29: Deferred -> Backlog. Stewart asked for the deferred tasks to go back to the backlog.
- 2026-12-29: Backlog -> Doing. Closing it: Stewart will not send the report. Criteria at claim: 7d9919e4.
- 2026-12-29: Doing -> Done. Closed without a report, by Stewart's decision; recorded in ADR-0578.
