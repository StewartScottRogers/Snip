---
id: BL-271
title: Verify managed and native debugging in real debuggers
priority: Normal
assignee: Stewart
pipeline: docs
depends-on: [BL-266, BL-267, BL-268, BL-269, BL-270]
touches: [Documentation/Wiki/Debugging-and-Native-AOT.md]
lane: no
requirement: none
created: 2026-12-17
completed:
---
# BL-271 — Verify managed and native debugging in real debuggers

## Goal

Stewart confirms in real debuggers what the repository cannot check: breakpoints, stepping and disassembly for a managed NuGet consumer and for a Native AOT binary.

## Context

Requirement item 7 Tests A and B and item 4 (full text in BL-264's Context): the automated tests (BL-267, BL-268, BL-269) check the symbol files and metadata; only a person can see a debugger stop on a breakpoint. Run once on Windows and once on macOS or Linux, using a release build from the pipeline (`v` preview tag or the `preview` pre-release) after BL-266 and BL-270 are done. The developer guide is `Documentation/Wiki/Debugging-and-Native-AOT.md`.

## Acceptance criteria

- [ ] Test A, Windows (Visual Studio or Rider): a consumer referencing `Snippy.Snip.Api` loads symbols from the .snupkg/NuGet symbol server, Source Link downloads `SnipClient.cs`, a breakpoint in `RunAsync` hits, stepping works, and the Disassembly window shows the managed code.
- [ ] Test A, macOS or Linux (Rider or `dotnet-dump`/lldb with SOS): symbols load and a breakpoint in `SnipClient` hits.
- [ ] Test B, Windows: the released native `snip.exe`-equivalent (AOT consumer build) is opened in Visual Studio or WinDbg with its `.pdb`; native symbols load, a breakpoint on a function in the Snip code hits, and native disassembly is shown; source-level stepping works or its absence is noted in the guide's limitations.
- [ ] Test B, macOS or Linux: the released binary is debugged in lldb or gdb with the `.dSYM` / `.dbg`; `image lookup`/`info functions` finds Snip symbols, `disassemble` works, a breakpoint hits.
- [ ] Any step that failed is recorded in the "AOT limitations" section of `Documentation/Wiki/Debugging-and-Native-AOT.md`, or filed as a task.

## Notes

Assignee Stewart, interactive only. Tick each box only after seeing it work. Check the guide's instructions are correct as you follow them and fix them where they are not.

## Log

- 2026-12-17: Created.
