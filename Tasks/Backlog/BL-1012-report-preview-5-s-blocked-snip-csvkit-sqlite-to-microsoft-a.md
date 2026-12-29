---
id: BL-1012
title: Report preview.5's blocked Snip.Csvkit.Sqlite to Microsoft as a false positive
priority: High
assignee: Stewart
pipeline: direct
depends-on: []
touches: [Documentation/Planning/Decisions/ADR-0578-a-numbered-release-is-tagged-only-after-defender-passes-its-windows-build.md]
requirement: none
created: 2026-12-28
completed:
---
# BL-1012 — Report preview.5's blocked Snip.Csvkit.Sqlite to Microsoft as a false positive

## Goal

Microsoft has Stewart's false-positive report for the blocked file of `v0.1.0-preview.5`, and its answer is recorded.

## Context

ADR-0578. Submit the release asset `Snippy.Snip.win-x64.0.1.0-preview.5.nupkg` (SHA-256
`c81889c57a82d1609087f12dee027ef8eff9aebca265ae26ab93160f9523c2fa`), naming the file
`tools/net10.0/win-x64/Snip.Csvkit.Sqlite.UnitLibrary.dll` and the detection `Trojan:Win32/Wacatac.B!ml` (signatures 1.469.1.0).
Only Stewart sends it: it uploads a file to an outside service.

## Acceptance criteria

- [ ] ADR-0578 says when the report was sent and what Microsoft answered.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Deferred. Cancelled by Stewart on 2026-12-29: no report to Microsoft
- 2026-12-29: Deferred -> Backlog. Stewart asked for the deferred tasks to go back to the backlog.
