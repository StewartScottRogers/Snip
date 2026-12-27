---
id: BL-774
title: Write characters outside the console's code page to a Windows console as they are
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-774 — Write characters outside the console's code page to a Windows console as they are

## Goal

Every snip command shows characters outside the console's code page on a Windows console as they are, not as ?.

## Context

ADR-0141 left console output going through the console's code page. Since BL-555 snip view decorates at a terminal, so this shows more: in a pseudo-console bat 0.27.0 showed Japanese text, an emoji and the line feed sign of -A, and snip view showed ? for each. The Rust upstreams write UTF-16 with WriteConsoleW. Commands ask ReferenceEquals(output, Console.Out) to know they write to a terminal, and that must stay true. ADR-0185 has what is done off Windows.

## Acceptance criteria

- [ ] In a Windows pseudo-console with code page 437, snip view shows a file holding Japanese text and an emoji as the pinned bat does.
- [ ] Redirected output is byte for byte what it was, and the console's code page is unchanged after the run.
- [ ] The decision is recorded in an ADR that names ADR-0141.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: be2bf8e1 47a1142d 1dc776d2 45a3a303.
