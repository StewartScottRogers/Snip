---
id: BL-307
title: Give snip json a disk IJqModuleFiles and wire -L, HOME and the origins into JqModuleSettings
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-215, BL-221]
touches: [Original/Jq/Snip.Jq.UnitLibrary, Original/Jq/Snip.Jq.UnitTests]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-307 — Give snip json a disk IJqModuleFiles and wire -L, HOME and the origins into JqModuleSettings

## Goal

`snip json` links jq modules from the real disk: `-L` paths, `~/.jq` and the default search path behave as jq-1.8.2 does.

## Context

BL-215 (ADR-0146) put jq's linker in `Snip.Jq.Evaluator/Modules` behind `IJqModuleFiles` and `JqModuleSettings`, with `modulemeta`, `get_search_list`, `get_prog_origin` and `get_jq_origin` registered by `JqModuleBuiltins.Register(catalogue, settings, host)`. The command (BL-221) must give `new JqCompiler(catalogue, settings)` real settings, measured on the pinned binary: `SearchPaths` is each `-L` path through `jq_realpath` (Windows: absolute even when missing), or `JqModuleSettings.DefaultSearchPaths`; `JqOrigin` is the executable's directory; `ProgramOrigin` is the realpath of `.`, or of the `-f` file's directory; `Home` is `HOME`, else on Windows `USERPROFILE`, else `HOMEDRIVE`+`HOMEPATH`, else none; `Newline` is CR LF on Windows. `JQ_LIBRARY_PATH` and `JQ_ORIGIN` are not read from the environment (measured). The disk `IJqModuleFiles` reads in text mode on Windows (CR LF to LF) and reports a directory as `Permission denied` on Windows, `It's a directory` elsewhere (src/jv_file.c).

## Acceptance criteria

- [x] A differential test runs `snip json -n -L <fixture> 'import "a" as a; a::f'` and the pinned jq on the same fixture and matches exit code, stdout and stderr.
- [x] A differential test pins `module not found: x` (exit 3) against the pinned jq.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.UnitLibrary passes every gate.

## Notes

No code changed in this run: BL-221 wired the disk module files and BL-222 added both differential tests. Checked on Windows on 2026-12-22: the 14 module and HOME differential tests pass against jq-1.8.2, the fast tests pass in 100 assemblies, and Snip.Jq.UnitLibrary has 0 members outside a quality gate.

## Log

- 2026-12-18: Created.
- 2026-12-18: BL-221 wired the disk IJqModuleFiles (JqDiskFiles), -L through jq_realpath, HOME/USERPROFILE/HOMEDRIVE+HOMEPATH and the program and jq origins into JqModuleSettings, with unit tests; what is left here is the two differential tests against the pinned jq.
- 2026-12-18: BL-222 added both differential tests in Conformance/Jq/Snip.Conformance.Jq.IntegrationTests (Modules_ImportFromTheLibraryPath_MatchesJq, Modules_NotFound_ExitsThree_MatchesJq); both pass against the pinned jq-1.8.2 on Windows. What is left here is ticking them and the quality gate.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a727823d 20463f53 f7529e65.
- 2026-12-22: Doing -> Done. snip json links jq modules from the real disk (-L, ~/.jq, the default search path) as jq-1.8.2 does; both differential tests pass.
