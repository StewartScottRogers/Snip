---
id: BL-112
title: Differential tests: snip view against bat 0.27.0
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-111]
touches: [Conformance/Bat, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed:
---
# BL-112 — Differential tests: snip view against bat 0.27.0

## Goal

Snip.Conformance.Bat.IntegrationTests runs snip view and the pinned bat 0.27.0 on the same fixtures and compares exit code, stdout and stderr byte for byte.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). As Conformance/Fd does. Pass --terminal-width and set COLORTERM explicitly in every coloured case so the output does not depend on the console. OS error text differs by platform (Bat.md, a directory): pin each platform or record it. Usage lines name the executable (bat.exe vs snip): a known difference if the harness cannot normalise it.

## Acceptance criteria

- [ ] Snip.Conformance.Bat.IntegrationTests exists, in Snip.slnx, every test carrying TestCategory Integration.
- [ ] Each row of Bat.md's Plain output, Decorations and Errors tables is a differential case and passes against the pinned bat 0.27.0 (or is one line in KnownDifferences.txt with its reason).
- [ ] With no pinned binary present, the cases end Inconclusive, as the Fd cases do.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: bfe4a319 c8e8acc0 c43e016b afa6a2f6.
