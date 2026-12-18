---
id: BL-111
title: Wire snip view: BatCommand composes the bat parts for output not to a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-113, BL-114, BL-115, BL-116, BL-117, BL-136, BL-137, BL-255, BL-253, BL-254, BL-139, BL-110]
touches: [Original/Bat/Snip.Bat.UnitLibrary/BatCommand.cs, Original/Bat/Snip.Bat.UnitLibrary/Snip.Bat.UnitLibrary.csproj, Original/Bat/Snip.Bat.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-111 — Wire snip view: BatCommand composes the bat parts for output not to a terminal

## Goal

snip view prints files as bat 0.27.0 does with standard output not a terminal: options, ranges, content, decorations, highlighting and themes composed, bat's exit codes 0, 1 and 2, and the info options.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/bin/bat/main.rs and src/controller.rs. Runtime errors print \\e[31m[bat error]\\e[0m: <message> on stderr and the remaining files still print, exit 1 (Bat.md, Errors). --version, -h, --help, --completion (bash, fish, zsh, ps1 scripts from assets/completions, bat's own MIT files), --acknowledgements (bat's NOTICE and the embedded assets' notices), --diagnostic, --config-file, --config-dir, --cache-dir and the cache subcommand. Keep snip --ai-help right. File the later work as tasks: the pager (--paging=always, --pager), --set-terminal-title, terminal colour-scheme detection.

## Acceptance criteria

- [ ] Every row of Bat.md's Plain output, Decorations and Errors tables is reproduced by snip view, pinned by unit tests in Snip.Bat.UnitTests.
- [ ] --version, --help, -h, --completion for each shell and --list-languages print bat 0.27.0's bytes, pinned by unit tests.
- [ ] snip --ai-help describes snip view's options.
- [ ] Tasks exist for the pager, --set-terminal-title and terminal colour-scheme detection.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 66411d24 f23b71a8 0fd16d58 e18902b8 e2545c4f.
