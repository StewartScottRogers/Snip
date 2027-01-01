---
id: BL-1045
title: Stop Microsoft Defender quarantining snip's SQLite library
priority: High
assignee: Stewart
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary]
requirement: none
created: 2027-01-01
completed:
---
# BL-1045 — Stop Microsoft Defender quarantining snip's SQLite library

## Goal

Defender no longer detects `Snip.Csvkit.Sqlite.UnitLibrary.dll` as shipped, so Windows users can run it and nuget.org lists it.

## Context

Defender (signatures 1.469.66.0, 2027-01-01) reports the library as `Trojan:MSIL/FormBook.CD!MTB`, a machine-learning
detection, and removes it. Seen in a local Release build of `1def761a` and in the files of preview.6, .7 and .10. A Debug
build is not removed. Probably a false positive (built from this repository's source, with no packages), not proven.
`Snippy.Snip.Api`, `Snippy.Snip.win-x64` and `win-arm64` carry the library as a file and are the three nuget.org does
not list (BL-1042), which is likely the cause. The native builds scanned (`snip-win-x64.zip`, `Snippy.Snip.Mcp.win-x64`)
are clean. It also stops Release builds of the solution on this computer.

Stewart's choices: (a) submit the DLL to Microsoft as a false positive
(https://www.microsoft.com/wdsi/filesubmission), recommended; (b) also have Claude change the library until Defender's
model no longer matches, which has no sure outcome and may not last; (c) a Defender exclusion on this computer, which
helps building here and no user.

## Acceptance criteria

- [ ] A Defender scan of the library from a Release build finds no threat.
- [ ] Microsoft's answer, or the change that cleared the detection, is recorded in Notes.

## Notes

## Log

- 2027-01-01: Created.
