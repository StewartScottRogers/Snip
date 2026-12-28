---
id: BL-1011
title: Settle why Defender blocks Snip.Csvkit.Sqlite of preview.5, and keep the next release from shipping a blocked file
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit, CommandLine/Cli, CommandLine/Composition, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-28
completed: 2026-12-28
---
# BL-1011 — Settle why Defender blocks Snip.Csvkit.Sqlite of preview.5, and keep the next release from shipping a blocked file

## Goal

It is known whether the file Defender blocks in `preview.5` is what our source builds, and a release cannot go out with a file Defender blocks on the computer that checks it.

## Context

Snippy reported it (message 20261228T185907Z). Defender, signatures 1.469.1.0, names the win-x64 `Snip.Csvkit.Sqlite.UnitLibrary.dll` `Trojan:Win32/Wacatac.B!ml`, a machine-learning detection; `snip csv` and `snip --help` then fail. Add no Defender exclusion, restore nothing from quarantine, and do not change code only to get past the detection: a false positive is reported to Microsoft by Stewart.

## Acceptance criteria

- [x] An ADR says what was found about the file's origin and what is checked before a release, and `snip --help` still lists the commands when one command's library cannot be loaded, with a unit test.

## Notes

- ADR-0578. A local pack of the tag was blocked by Defender too, on crossgen2's ReadyToRun output; byte equality with the released file is not established. `--ai-help` lists the commands the same way (same cause).
- The pre-release check is done by hand; no workflow enforces it.
- To submit to Microsoft: release asset `Snippy.Snip.win-x64.0.1.0-preview.5.nupkg` of `v0.1.0-preview.5` (SHA-256 `c81889c57a82d1609087f12dee027ef8eff9aebca265ae26ab93160f9523c2fa`), file `tools/net10.0/win-x64/Snip.Csvkit.Sqlite.UnitLibrary.dll`; run 52200567619, artifact `snip-tool-win-x64`.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 7e98ff00.
- 2026-12-28: Doing -> Done. ADR-0578 records the origin and the pre-release check; --help and --ai-help list every command when a command's library cannot be loaded.
