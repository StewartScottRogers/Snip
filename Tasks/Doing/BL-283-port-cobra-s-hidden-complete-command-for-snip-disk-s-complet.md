---
id: BL-283
title: Port cobra's hidden __complete command for snip disk's completion scripts
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduDynamicCompletion.cs, Original/Gdu/Snip.Gdu.UnitTests/GduDynamicCompletionTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduCommand.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-283 — Port cobra's hidden __complete command for snip disk's completion scripts

## Goal

snip disk __complete and __completeNoDesc answer as gdu 6.0.0's do, so the completion scripts snip disk completion prints can complete.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. The scripts call '<program> __complete <words>' (cobra v1.10.2, Apache-2.0, completions.go); with no argument gdu prints 'Error: requires at least 1 arg(s), only received 0' (measured). Note the scripts name gdu, not snip disk.

## Acceptance criteria

- [ ] snip disk __complete '' and __complete --t print the completions and directive line the pinned gdu prints.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: abccef37 96de3cbe.
