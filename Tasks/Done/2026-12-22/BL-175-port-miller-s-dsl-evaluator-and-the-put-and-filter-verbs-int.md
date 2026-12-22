---
id: BL-175
title: Port Miller's DSL evaluator and the put and filter verbs into Snip.Miller.Dsl.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-173, BL-188, BL-189, BL-190, BL-191, BL-192, BL-193, BL-194, BL-195, BL-196, BL-197, BL-198, BL-199, BL-200, BL-201, BL-310, BL-311, BL-312, BL-313, BL-314]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-175 — Port Miller's DSL evaluator and the put and filter verbs into Snip.Miller.Dsl.Evaluator

## Goal

Snip.Miller.Dsl.Evaluator runs a parsed Miller program over records, and put and filter are record transformers with every flag mlr 6.24.0 gives them.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate pkg/dsl/cst. References Snip.Miller.Records, Snip.Miller.Dsl.Parser and Snip.Miller.Dsl.Functions (ADR-0075). Semantics: absent rules (assigning absent is a no-op, absent + 1 is 1), begin and end blocks, out-of-stream variables, local scoping and types (var, str, num, int, float, bool, map, arr, funct), control flow, user functions and subroutines, unset, the filter statement inside put, emit/emitp/emitf/emit1 with lashed and indexed forms, tee/print/printn/eprint/dump and their redirects (> >> |, through injected seams), ENV, NR, FNR, FILENAME, M_PI, M_E and the separator variables. put and filter take every flag mlr help verb put and mlr help verb filter list (-q, -S, -F, -x, -f and -e program files through a reader seam, -s name=value). Type assertions fail with mlr: is_int type-assertion failed at NR=... FNR=... FILENAME=... (Miller.md, Errors).

## Acceptance criteria

- [x] put and filter accept every flag mlr help verb put / filter lists in 6.24.0, and each statement kind in Context has a unit test whose records or output were measured with the pinned binary.
- [x] Absent and empty semantics match mlr 6.24.0 for assignment, arithmetic and comparison, pinned by unit tests.
- [x] Runtime errors (type assertions, unknown functions) give Miller's exact messages, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

- 2026-12-18 close-out: mlr 6.24.0 help verb put and help verb filter list --explain -D -E -F -S -W -X -d -e -f -h -p -q -s -v -w -x, all of which DslVerbCommandLine takes (with -z); every statement kind in Context has measured rows in the evaluator tests (DslPut, DslEndBlock, DslFilter, DslEmit, DslEmitRedirect, DslDumpAndTee, DslPrintRedirect, DslWarningsAndStrictMode, DslConditionError, DslFunctionLiteral).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 0659aef4 27bad6a3 82574a4f 7126d4c3.
- 2026-12-18: Doing -> Deferred. Split for size (ADR-0150): the core landed as BL-310 (Done); the rest is BL-311 (emit family), BL-312 (tee, dump, redirects, writer flags), BL-313 (-w -W -z and the condition-error location suffix) and BL-314 (function literals). Revisit when those four are Done, then tick the first criterion and close it.
- 2026-12-18: Deferred -> Backlog. Requeued by Claude: it closes once BL-311..BL-314 are Done (now in its depends-on), so BL-176 waits on real work, not a Deferred task
- 2026-12-18: Backlog -> Doing. Criteria at claim: 0659aef4 27bad6a3 82574a4f 7126d4c3.
- 2026-12-18: Doing -> Done. Its five parts are Done: BL-310 (core evaluator, put and filter), BL-311 (emit family), BL-312 (tee, dump, redirects), BL-313 (-w -W -z and the location suffix) and BL-314 (function literals and funct values)
