---
id: BL-097
title: Wire snip list: EzaCommand composes the eza parts
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-091, BL-092, BL-104, BL-101, BL-102, BL-103, BL-094, BL-095, BL-125, BL-126, BL-127, BL-121, BL-122, BL-123, BL-124, BL-119]
touches: [Original/Eza/Snip.Eza.UnitLibrary/EzaCommand.cs, Original/Eza/Snip.Eza.UnitLibrary/Snip.Eza.UnitLibrary.csproj, Original/Eza/Snip.Eza.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-097 — Wire snip list: EzaCommand composes the eza parts

## Goal

snip list runs end to end: EzaCommand composes Snip.Eza.Options, Metadata, Sorting, Tree, Render and Git and answers with eza 0.23.5's bytes and exit codes.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Like FzfCommand (BL-079): the command parses through Snip.Eza.Options, lists the FILE arguments (or, when standard input is not a terminal and no FILE is given, the names read from it, split on EZA_STDIN_SEPARATOR), and prints through Render. A missing FILE prints '"nosuch": <OS message> (os error 2)' on standard error, lists the rest and exits 2, as measured. --code and --loc (lines-of-code counting) are out of this task: file them as follow-up tasks.

## Acceptance criteria

- [x] EzaCommand returns IsPorted true and an AiHelp listing the options snip list takes and its exit codes, so snip --ai-help shows them.
- [x] Unit tests over temporary directories cover the measured cases of Eza.md through EzaCommand: listing, filtering, sorting, tree, recurse, long view, standard input names, a missing FILE (exit 2) and parser errors (exit 2) and strict mode (exit 3).
- [x] Follow-up tasks are filed for --code/--loc and for any option left unported.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.UnitLibrary passes every gate.

## Notes

- EzaCommand composes Options, Sorting, Tree, Metadata and Render (Git stays for BL-288). Every rule was measured on the pinned eza 0.23.5 (Windows x64): arguments listed as files first (sorted, -I applies, -D/-f do not), then directories in command-line order headed `path:` when more than one argument was read; -T sorts all arguments together; a FILE prints as parent + platform separator + file name, the parent quoted apart (`'sp ace'\x.txt`) and painted `lp`; tree branches painted `xx`; `-T -aa` exits 3; missing FILE as `"path": <OS message> (os error N)`, exit 2.
- A manual run of snip.exe against eza.exe on the measured fixture matched exit code, stdout and stderr on every case but non-ASCII bytes (tree branches, icons), which the console host writes in the console code page until BL-164.
- Options not yet ported answer `snip list: --X is not yet ported from eza.` (exit 2); follow-ups BL-287 (--code/--loc), BL-288 (git), BL-289 (--total-size, -M, -@, -X, --smart-group, --short-nix), BL-290 (colour details with icons, uu/gu, link targets, EZA_GRID_ROWS), BL-291 (differential tests).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 21f649f7 a0bee4f1 2ec3e79d ade92053.
- 2026-12-18: Doing -> Done. snip list runs end to end: EzaCommand composes Options, Sorting, Tree, Metadata and Render with eza 0.23.5's measured bytes and exit codes; follow-ups BL-287 to BL-291
