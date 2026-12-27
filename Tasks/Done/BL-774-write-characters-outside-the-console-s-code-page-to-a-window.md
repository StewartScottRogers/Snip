---
id: BL-774
title: Write characters outside the console's code page to a Windows console as they are
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatWindowsConsoleTextTests.cs, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/Snip.Conformance.Bat.IntegrationTests.csproj, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepWindowsConsoleNamesTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-26
---
# BL-774 — Write characters outside the console's code page to a Windows console as they are

## Goal

Every snip command shows characters outside the console's code page on a Windows console as they are, not as ?.

## Context

ADR-0141 left console output going through the console's code page. Since BL-555 snip view decorates at a terminal, so this shows more: in a pseudo-console bat 0.27.0 showed Japanese text, an emoji and the line feed sign of -A, and snip view showed ? for each. The Rust upstreams write UTF-16 with WriteConsoleW. Commands ask ReferenceEquals(output, Console.Out) to know they write to a terminal, and that must stay true. ADR-0185 has what is done off Windows.

## Acceptance criteria

- [x] In a Windows pseudo-console with code page 437, snip view shows a file holding Japanese text and an emoji as the pinned bat does.
- [x] Redirected output is byte for byte what it was, and the console's code page is unchanged after the run.
- [x] The decision is recorded in an ADR that names ADR-0141.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Done as ADR-0485: `Snip.Console` writes a Windows console through `WriteConsoleW`.
- `touches` was widened to the differential test under code page 437 and to a comment in the rg console test that the change made false.
- C1 controls that a command passes on now reach the console also under code page 437, as they did under 65001. For names and attribute
  names of `snip list` that is BL-942's to close.

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: be2bf8e1 47a1142d 1dc776d2 45a3a303.
- 2026-12-26: Doing -> Done. Every snip command writes a Windows console as UTF-16, so characters outside its code page show as they are (ADR-0485).
