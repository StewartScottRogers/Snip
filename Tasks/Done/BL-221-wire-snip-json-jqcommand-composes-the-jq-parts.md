---
id: BL-221
title: Wire snip json: JqCommand composes the jq parts
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-211, BL-215, BL-216, BL-217, BL-218, BL-219, BL-220]
touches: [Original/Jq/Snip.Jq.UnitLibrary, Original/Jq/Snip.Jq.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-221 — Wire snip json: JqCommand composes the jq parts

## Goal

snip json behaves as jq-1.8.2: JqCommand parses options, compiles the program, registers every Builtins library, reads files or standard input, writes the outputs and returns jq's exit codes (0, 1 and 4 for -e, 2, 3, 5 and halt_error codes).

## Context

Filed by BL-026. Replace NotYetPorted.Report in JqCommand.cs. Exit codes and messages in Jq.md (`Could not open file missing.json: No such file or directory`, exit 2). Keep snip --ai-help right for snip json. Add the attribution in Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md wherever Snip ships notices. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Each exit code in Jq.md has a unit test through JqCommand.
- [x] snip --ai-help describes snip json and its options.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.UnitLibrary passes every gate.

## Notes

- Translated `main`/`process` (src/main.c) and `jq_util_input_*` (src/util.c) of jq-1.8.2 into `JqRun` and `JqInputs`; `JqCommand` answers the parse outcomes. Seams: `JqSystem`, `IJqFiles` (module, argument, `-f` and input files), `JqDiskFiles` (real disk, text mode on Windows). Every builtin library is registered: core, strings, math, paths, dates (with the clock), modules.
- Left by BL-220: headless, so no colour without `-C` and no program means `.`; `-L` paths through `jq_realpath`; `-f` loaded with `jv_load_file` (and `program file contains NUL bytes`); CR LF on Windows unless `-b`, on stdout and stderr alike (`JqStreams`).
- Left by BL-240/BL-242: `IJqProcessHost` is `JqProcessHost` (env, input_filename `"<stdin>"`, input_line_number, debug/stderr); `JqHalt` writes `JqMessageText.HaltMessage` and exits with its code, reading no further input.
- BL-307's wiring is done here because it was small and in these touches: the disk `IJqModuleFiles`, `-L`, `HOME`/`USERPROFILE`/`HOMEDRIVE`+`HOMEPATH`, program and jq origins. BL-307 keeps its differential tests.
- Stack: the run goes on a 256 MiB thread (`JqDeepStackRunner`) because non-tail recursion still nests on the thread's stack (BL-302) and an overflow kills snip and snip-mcp; `def f: ... (. - 1 | f) + 1; 100000 | f` now matches jq. A margin, not BL-302's fix.
- Measured by hand against the pinned jq.exe (Windows, Git Bash, stdin from a file, byte comparison of exit code, stdout and stderr): about 90 distinct command lines (options, exit codes, errors and positions, files, modules, every builtin library, 100,000-deep recursion); all match but two, kept as they are: `-e 'halt_error(-3)'` (jq exits 3, snip 0: `JqHalt` keeps only the clamped code, filed BL-345) and `--run-tests` (not yet ported). `get_jq_origin` gives snip's own directory, by design.
- Not measured: Linux/macOS answers for a directory as an input file (`Is a directory`, from util.c's reading), and `realpath` resolving symbolic links there. No differential test project was added (the task does not ask; BL-307 has the jq differential criteria). No NOTICE file exists in the repository; the attribution stays in the project CLAUDE.md.
- Tests: 103 in Snip.Jq.UnitTests (exit codes 0, 1, 2 for usage/input file/-f file, 3, 4, 5 and halt_error n through JqCommand); Snip.Jq.UnitLibrary 100% line, 100% branch, 64 members, 0 failing, worst CRAP 10. Api, Composition, Console and Mcp unit tests green.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: ceb88cc1 5e5f3951 f7529e65.
- 2026-12-18: Doing -> Done. snip json runs jq-1.8.2's options, output and exit codes end to end; every builtin library registered
