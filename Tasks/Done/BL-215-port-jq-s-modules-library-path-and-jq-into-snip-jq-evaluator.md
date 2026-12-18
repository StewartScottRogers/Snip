---
id: BL-215
title: Port jq's modules, library path and ~/.jq into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240, BL-241, BL-242]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Modules, Original/Jq/Snip.Jq.Evaluator.UnitTests/Modules]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-215 — Port jq's modules, library path and ~/.jq into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator resolves import and include directives, modulemeta, get_search_list, -L search paths and the ~/.jq library as jq-1.8.2 does.

## Context

Filed by BL-026. Measured: `import "x" as x; 1` gives `jq: error: module not found: x`, a blank line, `jq: 1 compile error`, exit 3; HOME/.jq holding `def hello: "hi";` makes `jq -n hello` print "hi". Measure whether JQ_LIBRARY_PATH and JQ_ORIGIN are read from the environment before relying on them. Files through the file-system seam, tests in a temporary directory. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] import, include, import ... as $data (JSON data modules) and ~/.jq each have a unit test against measured behaviour.
- [x] The module-not-found error renders exactly as measured, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

- Plan and decision: ADR-0146. `Modules/` holds the linker (src/linker.c translated: process_dependencies last to first, load_library, find_lib, validate_relpath, build_lib_search_chain, default_search), the `IJqModuleFiles` seam and `JqModuleSettings`, and the module builtins (`JqModuleBuiltins.Register`: modulemeta, get_search_list, get_prog_origin, get_jq_origin). Exported functions become wrapper definitions (`alias::name`, `name` for include) that rebuild the module's own world; data values are seeded variables.
- Engine hooks (outside `Modules/`, kept small, rebased onto BL-300's driver without conflict): `Engine/JqResolver.cs` gains `Calls` (one field, one line in ResolveCall); `Engine/JqCompiler.cs` gains a `(catalogue, JqModuleSettings)` constructor (the old one finds no module) and links before resolving; `Engine/JqCompilation.cs` takes the link (module messages render first and count apart, linked definitions bind after the prelude, seeds before everything).
- Measured on the pinned jq-1.8.2 (Windows): JQ_LIBRARY_PATH and JQ_ORIGIN are not read from the environment; a module exports only its own definitions; later directives shadow earlier ones; includes shadow builtins; unreached library definitions' errors are never reported, and reached ones only when the main program has none; module not found / circular import reset the count to 1; a directory is `Permission denied` on Windows. Paths in pinned messages are the fake disk's.
- Tests drive the linker through an in-memory fake of `IJqModuleFiles` (`Modules/FakeModuleFiles`) rather than a temporary directory: the evaluator never touches the disk, so the disk implementation and its tests belong to the command (BL-305).
- Not done here: the command's disk seam and -L/HOME/origin wiring (filed BL-305); `$__loc__` inside a module still says `<top-level>` (filed BL-306).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 63ba3b45 13f55904 820b28fd.
- 2026-12-18: Doing -> Done. Snip.Jq.Evaluator links import, include, data imports and ~/.jq as jq-1.8.2 does, with modulemeta, get_search_list, get_prog_origin and get_jq_origin (ADR-0146)
