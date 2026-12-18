---
id: BL-098
title: Add differential tests: snip list against pinned eza
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-097]
touches: [Conformance/Eza, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-098 — Add differential tests: snip list against pinned eza

## Goal

Differential tests run snip list and the pinned eza 0.23.5 on the same fixtures and compare exit code, standard output and standard error byte for byte.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Like the fzf differential tests (BL-080): a Conformance/Eza integration test project on Conformance/Harness, reading SNIP_UPSTREAM_EZA (Set-DifferentialEnvironment.ps1 already knows eza). The harness always redirects standard input, and eza then reads file names from it, so every case names its paths (.). eza publishes no macOS binary: cases end Inconclusive there. Timestamps, owners and attributes differ by platform and by fixture creation time: use --no-time or a fixed --time-style with fixture times set, and pin platform-dependent cases per platform or in KnownDifferences.txt.

## Acceptance criteria

- [x] Conformance/Eza holds differential cases for every row of Eza.md's measurements table and exit code table, each passing against the pinned eza 0.23.5 on Windows.
- [x] Every difference kept on purpose is one line in KnownDifferences.txt.
- [x] dotnet build is clean and the fast tests are green; the cases carry TestCategory Integration.

## Notes

- Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs: 56 cases on Eza.md's fixture (every Measurements and Exit codes row, plus the time styles, strict mode, EZA_COLORS, COLUMNS, NO_COLOR, standard input names and EZA_STDIN_SEPARATOR). Windows: 54 pass, the --code case ends Inconclusive while snip answers 'not yet ported' (BL-287, KnownDifferences.txt), the Unix -lgH case is skipped. Also measured by hand on Linux x86_64 (eza musl release and a linux-x64 snip under WSL): every case matches except -i (the inode differs between the two fixture copies, so the Unix case is -lgH) and --sort=bogus, whose Unix list adds inode (filed as BL-301, KnownDifferences.txt; the case runs on Windows only). It also covers BL-291's criteria.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 93f3769e 941d0733 d86305aa.
- 2026-12-18: Doing -> Done. Conformance/Eza compares snip list with eza 0.23.5 byte for byte on every Eza.md row: 54 pass on Windows, --code Inconclusive until BL-287
