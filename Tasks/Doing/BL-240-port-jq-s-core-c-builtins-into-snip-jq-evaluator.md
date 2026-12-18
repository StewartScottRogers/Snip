---
id: BL-240
title: Port jq's core C builtins into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core, Original/Jq/Snip.Jq.Evaluator.UnitTests/Core]
requirement: none
created: 2026-12-17
completed:
---
# BL-240 — Port jq's core C builtins into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator provides jq-1.8.2's core C builtins: length, utf8bytelength, keys, keys_unsorted, type, error/0 and error/1, empty, not, has, contains, getpath, input, debug/0 and debug/1, stderr, input_filename, halt, halt_error/0 and /1, env, builtins, tojson, fromjson, tostring, tonumber, infinite, nan, isinfinite, isnan, isnormal, sort, the _sort_by/_group_by/_unique_by/_min_by/_max_by implementations, implode, explode, and every other src/builtin.c function that no Builtins.* task (BL-216 Strings, BL-217 Math, BL-218 Paths, BL-219 Dates) covers.

## Context

One file per builtin in Core, each registered through BL-243's catalogue interface; tests in Core. Check BL-216..BL-219's Goal lines before porting a builtin so none is ported twice. debug and stderr write to a sink the host supplies, measured byte for byte (`["DEBUG:",x]` on stderr). halt_error's exit codes and output are measured. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [ ] Each builtin above has a unit test whose expected output, error message or exit code was measured from jq-1.8.2.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: d6be9fed afa6a2f6.
