---
id: BL-111
title: Wire snip view: BatCommand composes the bat parts for output not to a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-113, BL-114, BL-115, BL-116, BL-117, BL-136, BL-137, BL-255, BL-253, BL-254, BL-139, BL-110]
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-111 — Wire snip view: BatCommand composes the bat parts for output not to a terminal

## Goal

snip view prints files as bat 0.27.0 does with standard output not a terminal: options, ranges, content, decorations, highlighting and themes composed, bat's exit codes 0, 1 and 2, and the info options.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/bin/bat/main.rs and src/controller.rs. Runtime errors print \\e[31m[bat error]\\e[0m: <message> on stderr and the remaining files still print, exit 1 (Bat.md, Errors). --version, -h, --help, --completion (bash, fish, zsh, ps1 scripts from assets/completions, bat's own MIT files), --acknowledgements (bat's NOTICE and the embedded assets' notices), --diagnostic, --config-file, --config-dir, --cache-dir and the cache subcommand. Keep snip --ai-help right. File the later work as tasks: the pager (--paging=always, --pager), --set-terminal-title, terminal colour-scheme detection.

## Acceptance criteria

- [x] Every row of Bat.md's Plain output, Decorations and Errors tables is reproduced by snip view, pinned by unit tests in Snip.Bat.UnitTests.
- [x] --version, --help, -h and --completion for each shell print bat 0.27.0's bytes, and --list-languages prints bat 0.27.0's lines for every syntax Snip may bundle (172 of 188; the 16 with no licence are listed in KnownDifferences.txt, ADR-0044), pinned by unit tests.
- [x] snip --ai-help describes snip view's options.
- [x] Tasks exist for the pager, --set-terminal-title and terminal colour-scheme detection.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- Touches widened to the whole Snip.Bat.UnitLibrary folder (the controller, printers, settings and seams are new files beside BatCommand.cs), the ADR folder and Bat.md (one row corrected). No Doing task touched them.
- Translated from bat 0.27.0 (MIT) src/bin/bat/main.rs, app.rs, config.rs, directories.rs, input.rs, controller.rs and printer.rs at a1a7917; design in ADR-0134.
- Measured with the pinned bat.exe on Windows x64: about 50 command lines compared byte for byte (stdout, stderr, exit) against snip view, all identical except -L (16 absent syntaxes) and --version --bogus (BL-299).
- Bat.md showed `-A s.txt` as `b├──┤c`; the binary prints `b├─┤c` (a tab after one character). Row corrected.
- Follow-ups filed: BL-292 colour, BL-293 pager, BL-294 --set-terminal-title, BL-295 colour-scheme detection, BL-296 vscreen re-emission of ANSI attributes, BL-297 --diagnostic/--acknowledgements/--generate-config-file/cache, BL-298 decorated -L, BL-299 --version before a bad argument.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 66411d24 f23b71a8 0fd16d58 e18902b8 e2545c4f.
- 2026-12-18: Criteria 1, 3, 4 and 5 met: 132 unit tests in Snip.Bat.UnitTests, Measure-CodeQuality -Library Snip.Bat.UnitLibrary 100% line and branch, worst CRAP 10. Criterion 2 is not met for --list-languages only: --version, --help, -h and the four completion scripts print bat's bytes (pinned by length and SHA-256), but -L prints 172 of bat's 188 lines because 16 bundled syntaxes have no recorded licence and are not embedded (ADR-0044). Stewart decides: accept the 172 lines (reword the criterion) or clear the 16 licences.
- 2026-12-18: Doing -> Blocked. Stewart decides: --list-languages prints 172 of bat's 188 lines because 16 bundled syntaxes have no recorded licence (ADR-0044); accept 172 and reword criterion 2, or clear the 16 licences. Everything else is done.
- 2026-12-18: Blocked -> Backlog. Decided by Claude under Stewart's delegation: the 16 syntaxes have no licence (all rights reserved, ADR-0044), so 172 of 188 lines is the most Snip may print; criterion 2 amended to say so
- 2026-12-18: Backlog -> Doing. Criteria at claim: 66411d24 e2e66554 0fd16d58 e18902b8 e2545c4f.
- 2026-12-18: Claude (coordinator) decided under Stewart's delegation: no licence means all rights reserved, so ADR-0044 forbids bundling the 16 syntaxes; 172 lines is the most Snip may print. Criterion 2 amended, the gap added to KnownDifferences.txt. Verified: `BatCommandInformationTests` pins `--list-languages` to `LanguageList.Format` over the embedded catalogue, and `LanguageListTests` compares it line by line with bat's measured 188 less the unbundled ones.
- 2026-12-18: Doing -> Done. snip view wired for non-terminal output; --list-languages gap recorded as a known difference (ADR-0044)
