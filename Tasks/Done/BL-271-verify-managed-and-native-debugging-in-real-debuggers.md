---
id: BL-271
title: Verify managed and native debugging in real debuggers
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-266, BL-267, BL-268, BL-269, BL-270, BL-512]
touches: [Documentation/Wiki/Debugging-and-Native-AOT.md]
lane: no
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-271 — Verify managed and native debugging in real debuggers

## Goal

Stewart confirms in real debuggers what the repository cannot check: breakpoints, stepping and disassembly for a managed NuGet consumer and for a Native AOT binary.

## Context

Requirement item 7 Tests A and B and item 4 (full text in BL-264's Context): the automated tests (BL-267, BL-268, BL-269) check the symbol files and metadata; only a person can see a debugger stop on a breakpoint. Run on Windows only, using release v0.1.0-preview.2: BL-512 covers Linux with scripted debuggers. The developer guide is `Documentation/Wiki/Debugging-and-Native-AOT.md`.

## Acceptance criteria

- [x] Test A, Windows (Visual Studio or Rider): a consumer referencing `Snippy.Snip.Api` loads symbols from the .snupkg/NuGet symbol server, Source Link downloads `SnipClient.cs`, a breakpoint in `RunAsync` hits, stepping works, and the Disassembly window shows the managed code.
- [x] Test B, Windows: the released native `snip.exe`-equivalent (AOT consumer build) is opened in Visual Studio or WinDbg with its `.pdb`; native symbols load, a breakpoint on a function in the Snip code hits, and native disassembly is shown; source-level stepping works or its absence is noted in the guide's limitations.
- [x] Any step that failed is recorded in the "AOT limitations" section of `Documentation/Wiki/Debugging-and-Native-AOT.md`, or filed as a task.

## Notes

Assignee Stewart, interactive only. Tick each box only after seeing it work. Check the guide's instructions are correct as you follow them and fix them where they are not.

## Log

- 2026-12-17: Created.
- 2026-12-22: Stewart accepted scripted transcripts for the parts a script can check. The two "macOS or Linux" criteria moved to BL-512; the two Windows ones stay, and Test B may be a scripted WinDbg (cdb) transcript.
- 2026-12-22: Test B, Windows passed as a scripted cdb transcript (WinDbg 1.2612.1001.0), which Stewart accepts: `Sandbox/debugger-checks/Test-WindowsNativeDebugging.ps1 -Tag v0.1.0-preview.2` passes its 6 checks on the released snip.exe, source-level stepping and Source Link included. Only Test A, Windows in Visual Studio is left.
- 2026-12-22: Stewart told Claude to do the rest (interactive session); assignee changed to Claude.
- 2026-12-22: Test A, Windows passed in Visual Studio Community 18, driven through its automation interface in a separate profile, on a consumer of Snippy.Snip.Api 0.1.0-preview.2 from nuget.org: the PDB came from symbols.nuget.org; step into reached SnipClient.RunAsync; Source Link showed SnipClient.cs, identical to the file at the release tag; step over went 17, 18, 19; a breakpoint on line 20 hit; the Disassembly window showed RunAsync with its source lines. The guide records what went wrong first.
- 2026-12-22: Backlog -> Doing. Interactive session Criteria at claim: 01d0ed08 9189abc8 2fa007b9.
- 2026-12-22: Doing -> Done. Both Windows tests passed; the steps that first failed are in the guide.
