---
id: BL-160
title: Port fzf shell integration: snip fuzzy --bash, --zsh, --fish and --nushell print fzf scripts
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-079]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfShellScripts.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-160 — Port fzf shell integration: snip fuzzy --bash, --zsh, --fish and --nushell print fzf scripts

## Goal

snip fuzzy --bash, --zsh, --fish and --nushell print the same scripts as fzf 0.76.0 with exit 0, instead of reporting not yet ported.

## Context

BL-079 wired filter mode; these answer through NotYetPorted (FzfFilterMode.Handles). Measured: `fzf --bash` prints `### key-bindings.bash ###` and the scripts, exit 0, even with -f. The scripts call `fzf`; decide (ADR) whether snip prints them verbatim as fzf does - matching the upstream bytes is the default. Measure each from the pinned binary.

## Acceptance criteria

- [x] Each of --bash, --zsh, --fish and --nushell prints the pinned fzf's bytes, exit 0, checked by unit tests.
- [x] snip --ai-help lists the four options.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary passes every gate.

## Notes

- Measured fzf 0.76.0 (stdout a file, stdin empty): --bash 29,083 bytes/941 lines, --zsh 24,114/684, --fish 19,153/510, --nushell 30,809/717, LF only, empty stderr, exit 0; SHA-256s pinned in FzfCommandTests and ADR-0158. The Windows binary and the Linux binary under WSL Ubuntu print identical bytes, so snip has nothing to choose by OS.
- Combinations measured: the last of --version/--help/--man/--bash/--zsh/--fish/--nushell wins (Snip.Fzf.Options already models it); a shell option wins over -f before or after it; FZF_DEFAULT_OPTS takes part; an unknown option still fails first (exit 2). Each is a unit test.
- Decided (ADR-0158): print the scripts verbatim, still calling `fzf`. snip fuzzy --bash/--zsh/--fish/--nushell through the built snip.exe is byte-identical to fzf.exe (cmp).
- FzfCommand.Run went to complexity 12 with a fourth show branch; the shown texts moved into one switch, ShownText. FzfFilterMode.Handles no longer checks ShellIntegration: FzfCommand answers it first.
- Outside `touches` (new files or merge=union lines; no task in Doing touches them): FzfShellScriptsTests.cs (one test class per production class), ADR-0158 and its README row, and the Shell integration row of Documentation/Product/Upstreams/Fzf.md ("later task" -> "yes").
- Note for whoever owns ADRs: Documentation/Planning/Decisions/README.md keeps a stale `[0149](ADR-0149-gdu-show-symlink-target-...)` row pointing at a file that no longer exists (the gdu ADR is now 0156).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fd1ab1bd d5ca1158 a0de1409.
- 2026-12-18: Doing -> Done. snip fuzzy --bash, --zsh, --fish and --nushell print fzf 0.76.0's scripts byte for byte, exit 0
