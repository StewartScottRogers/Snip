---
id: BL-739
title: Take a root or pattern that is not UTF-8 on snip disk's command line
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-731]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Unix]
requirement: none
created: 2026-12-23
completed:
---
# BL-739 — Take a root or pattern that is not UTF-8 on snip disk's command line

## Goal

`snip disk` scans a root whose path is not UTF-8, given on the command line or as the working directory, on Linux and macOS as gdu 6.0.0 does.

## Context

BL-731 (ADR-0297) reads such names below a root, but .NET gives a program its arguments and its working directory with U+FFFD in place of each such byte, so the root is not found. Linux has the bytes in `/proc/self/cmdline` and `getcwd`; macOS has them in `getcwd` and in `_NSGetArgv`. The same holds for `-i`, whose path never equals a scanned one, and for mount points under `--no-cross`. `PathBytes.TextOf` gives the text to use.

## Acceptance criteria

- [ ] On Linux, `snip disk -np` with a root named `d` + `FF`, and without a root inside it, lists what the pinned gdu lists.
- [ ] On Linux, `-i` with such a path leaves out that directory and not one named with U+FFFD beside it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
