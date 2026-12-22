---
id: BL-512
title: Check debugging of a published release with real debuggers on Linux and Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Sandbox/debugger-checks, Documentation/Wiki/Debugging-and-Native-AOT.md]
lane: no
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-512 — Check debugging of a published release with real debuggers on Linux and Windows

## Goal

One command per system proves that a published release can be debugged on Linux x64 and Windows x64.

## Context

Supports BL-271: Stewart accepted scripted debugger transcripts for all but the managed package in Visual Studio (2026-12-22). The scripts use the release's own files, checked against its SHA256SUMS: gdb, lldb and SOS in a container on Linux, cdb from WinDbg on Windows.

## Acceptance criteria

- [x] `docker run --rm --cap-add=SYS_PTRACE snip-debugger-check v0.1.0-preview.2` exits 0: native gdb and lldb and managed lldb with SOS each hit a breakpoint in Snip code, show its source line and disassemble it.
- [x] `Sandbox/debugger-checks/Test-WindowsNativeDebugging.ps1 -Tag v0.1.0-preview.2` exits 0: cdb does the same on `snip.exe`, and Source Link fetches the source.
- [x] `Documentation/Wiki/Debugging-and-Native-AOT.md` says how to run both.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Interactive session Criteria at claim: e3e7d5a7 5732f519 52657a2d.
- 2026-12-22: Doing -> Done. Linux script 15/15 and Windows script 6/6 checks passed on v0.1.0-preview.2.
