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
completed: 2026-12-18
---
# BL-112 — Differential tests: snip view against bat 0.27.0

## Goal

Snip.Conformance.Bat.IntegrationTests runs snip view and the pinned bat 0.27.0 on the same fixtures and compares exit code, stdout and stderr byte for byte.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). As Conformance/Fd does. Pass --terminal-width and set COLORTERM explicitly in every coloured case so the output does not depend on the console. OS error text differs by platform (Bat.md, a directory): pin each platform or record it. Usage lines name the executable (bat.exe vs snip): a known difference if the harness cannot normalise it.

## Acceptance criteria

- [x] Snip.Conformance.Bat.IntegrationTests exists, in Snip.slnx, every test carrying TestCategory Integration.
- [x] Each row of Bat.md's Plain output, Decorations and Errors tables is a differential case and passes against the pinned bat 0.27.0 (or is one line in KnownDifferences.txt with its reason).
- [x] With no pinned binary present, the cases end Inconclusive, as the Fd cases do.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Snip.Conformance.Bat.IntegrationTests: 35 cases (15 plain, 2 standard input, 9 decorated at --terminal-width=40, 6 errors on every platform, 3 with the OS error text on Windows and Linux only). Every case sets BAT_CONFIG_PATH to an empty fixture file, removes the other BAT_* option variables, NO_COLOR and PAGER, and sets COLORTERM=truecolor.
- Windows: 35 of 35 match bat.exe 0.27.0 byte for byte, --bogus included (snip already names bat.exe in the usage lines). Without SNIP_UPSTREAM_BAT and with no bat on PATH all 35 end Inconclusive (shown as Skipped).
- Linux: snip published linux-x64 and run under WSL Ubuntu against bat-v0.27.0-x86_64-unknown-linux-musl on the same 35 command lines and fixture: 35 of 35 identical (missing file, a directory and --bogus included). macOS unmeasured, so the OS-text cases run on Windows and Linux only.
- The Errors row's colour-on half (-f --theme nosuch: [bat warning] in yellow) is not compared: colour is BL-292 and snip answers exit 2; one line in KnownDifferences.txt.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: bfe4a319 c8e8acc0 c43e016b afa6a2f6.
- 2026-12-18: Doing -> Done. snip view matches bat 0.27.0 on 35 differential cases on Windows and Linux; colour-on theme warning recorded as a known difference (BL-292)
