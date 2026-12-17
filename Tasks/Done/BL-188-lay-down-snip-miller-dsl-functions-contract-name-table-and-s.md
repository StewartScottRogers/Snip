---
id: BL-188
title: Lay down Snip.Miller.Dsl.Functions' contract, name table and seams
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-188 — Lay down Snip.Miller.Dsl.Functions' contract, name table and seams

## Goal

Snip.Miller.Dsl.Functions has the function contract, a name table of all 266 functions mlr 6.24.0 lists with Miller's arity, Miller's unknown-name and arity errors, the injected seams, and one empty registrar file per function class that the class tasks fill in.

## Context

Split from BL-174. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/bifs) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output, with mlr -n put 'end{print ...}'. BCL only. ADR-0075 lays out the parts; values come from Snip.Miller.Records (MillerValue, MillerMap). Reference Snip.Miller.Records (one project reference). Name table: every name in mlr help list-functions with its class (mlr help list-function-classes, mlr help list-functions-in-class <class>) and arity (fixed, range or variadic, from mlr help function <name> and measured). Measured on the pinned binary: an unknown name gives 'mlr: function name not found: nosuch' (exit 1); a wrong count gives 'mlr: function strlen invoked with 2 arguments; expected 1' (and '... with 0 arguments; expected 1'); measure the wording for range and variadic arities. Seams the class tasks use: a function delegate over MillerValue arguments; a context carrying an injected TimeProvider (systime, uptime), a time-zone lookup (TZ name -> TimeZoneInfo or not found; the pinned Windows binary has no zone database and answers (error) to strftime_local(0,"%Y","Asia/Tokyo")), the TZ environment value, a system-command runner (system, exec, hostname, os, version), a file-status seam for stat and a callback delegate for higher-order functions so this library never references the evaluator. Class registrars: one file per folder - Arithmetic/, Boolean/, Collections/, Conversion/, Hashing/, HigherOrder/, Math/, Stats/, String/, System/, Time/, Typing/ - each registering nothing yet, listed once in the registrar list, so each class task edits only its own folder. A name in the table with no implementation yet answers through a single not-yet-ported path the evaluator can report. Record the contract in an ADR.

## Acceptance criteria

- [x] Every function in mlr help list-functions (6.24.0) is in the name table with its class and Miller's arity, pinned by a unit test that lists all 266 names.
- [x] An unknown name gives mlr: function name not found: <name>, and a wrong argument count gives Miller's measured arity message, each pinned by a unit test.
- [x] The time-zone lookup, TimeProvider, system runner and higher-order callback seams exist and each class folder has its registrar file, so a class task changes only its own folder.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

- Measured on mlr 6.24.0 (Windows): 266 names over 12 classes; arity from `mlr help usage-functions-by-class` (#args=). Wordings: unknown `mlr: function name not found: X`; fixed `invoked with N argument(s); expected K` (singular for 1); multi-arity (1,2 / 2,3 / 1,2,3) `mlr: at CST BuildMultipleArityFunctionCallsiteNode: function name not found: X`; range/variadic `takes minimum|maximum argument count M; got N`. mapexcept/mapselect are variadic with minimum 1; the other variadics accept 0. All exit 1.
- Decision (ADR-0082): folder namespaces end in `Functions` (`...Functions.MathFunctions`) because `System`, `Math`, `String`, `Boolean` namespaces would hide the BCL types throughout the library. Folders keep the names the task gives.
- Decision: `version` is not in the system runner; it is Miller's own version text, a constant for the System class task. Real seam implementations (zone lookup, process runner, stat) are left to the class tasks (Time, System) or the host.
- Not-yet-ported path: `MillerFunctionRegistry.Resolve` gives `NotYetPorted` with `snip data: function X not yet ported from Miller.` for the evaluator to report with exit 2.
- `MillerFunctionNameTable.cs` was generated from the binary's output with a throwaway PowerShell script. Measure-CodeQuality -Library Snip.Miller.Dsl.Functions.UnitLibrary: 0 failing members. Solution build clean; fast tests green. CI criteria on Linux/macOS: the change has no platform-dependent code or tests.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: fa3f08af 69138f24 b9bf9ab3 73618814.
- 2026-12-17: Doing -> Done. Snip.Miller.Dsl.Functions has its contract, the measured 266-name table with arity errors, injected seams and one registrar per class folder
