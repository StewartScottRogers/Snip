---
id: BL-240
title: Port jq's core C builtins into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core, Original/Jq/Snip.Jq.Evaluator.UnitTests/Core, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqInterpreter.Functions.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqValueOrder.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqValueText.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine/JqInterpreterTests.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0131-jq-core-builtins-reach-the-host-through-a-process-host-and-halt-by-exception.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-240 — Port jq's core C builtins into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator provides jq-1.8.2's core C builtins: length, utf8bytelength, keys, keys_unsorted, type, error/0 and error/1, empty, not, has, contains, getpath, input, debug/0 and debug/1, stderr, input_filename, halt, halt_error/0 and /1, env, builtins, tojson, fromjson, tostring, tonumber, infinite, nan, isinfinite, isnan, isnormal, sort, the _sort_by/_group_by/_unique_by/_min_by/_max_by implementations, implode, explode, and every other src/builtin.c function that no Builtins.* task (BL-216 Strings, BL-217 Math, BL-218 Paths, BL-219 Dates) covers.

## Context

One file per builtin in Core, each registered through BL-243's catalogue interface; tests in Core. Check BL-216..BL-219's Goal lines before porting a builtin so none is ported twice. debug and stderr write to a sink the host supplies, measured byte for byte (`["DEBUG:",x]` on stderr). halt_error's exit codes and output are measured. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [x] Each builtin above has a unit test whose expected output, error message or exit code was measured from jq-1.8.2.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Delivered in `Core/` (ADR-0131): one `IJqBuiltin` per file, registered by `JqCoreBuiltins.Register(catalogue, IJqProcessHost)`; `IJqProcessHost` gives env, input_filename, input_line_number and the debug/stderr sinks; `JqMessageText` renders their measured stderr bytes; `halt`/`halt_error` throw `JqHalt` (exit code per main.c, measured on Windows with `$LASTEXITCODE`). Also ported, as unowned builtin.c functions: `_negate`, the eleven binop functions (`_plus` ... `_greatereq`), `toboolean`, `input_line_number`, and the bytecoded `range/2`.
- `range/2` and `debug/1` are engine intrinsics (generators); `empty`, `error/0,1`, `input`, `getpath` already were and have measured tests in `Core/JqIntrinsicBuiltinsTests`. `builtins` gives jq-1.8.2's measured 226-entry list.
- Touches widened during the run (no task in Doing touched them): `JqInterpreter.Functions.cs` (two intrinsics), `JqValueOrder.cs` (NaN orders as jq: `nan < nan` true, `nan == nan` false), `JqValueText.cs` (`Describe` now cuts as `jv_dump_string_trunc`, closing quote/bracket, shared with `JqPathErrors.Truncate`), three rows of `Engine/JqInterpreterTests.cs` that pinned the unclosed cut (re-measured), the project `CLAUDE.md`, ADR-0131 and its index row.
- For BL-216/BL-217: tojson, fromjson, tostring, implode, explode, tonumber, infinite, nan, isinfinite, isnan, isnormal are done here. Left to their owners: format, split/1, startswith, endswith, _strindices, trim family, _match_impl (BL-216); libm, have_decnum, have_literal_numbers (BL-217); setpath, delpaths (BL-218); dates (BL-219); get_search_list, get_prog_origin, get_jq_origin, modulemeta (BL-215). Not reproduced: jq's depth limits (`Containment check too deep`, `Comparison too deep`).
- Coverage: Snip.Jq.Evaluator.UnitLibrary 100% line, 100% branch, 0 failing members (worst CRAP 10).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: d6be9fed afa6a2f6.
- 2026-12-18: Doing -> Done. Snip.Jq.Evaluator registers jq-1.8.2's core C builtins (Core/, ADR-0131) with measured tests; range/2 and debug/1 are intrinsics
