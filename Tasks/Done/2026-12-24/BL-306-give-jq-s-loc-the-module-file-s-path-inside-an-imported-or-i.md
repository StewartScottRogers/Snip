---
id: BL-306
title: Give jq's $__loc__ the module file's path inside an imported or included module
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-215]
touches: [Original/Jq/Snip.Jq.Parser.UnitLibrary/Syntax/JqLocation.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqInterpreter.Values.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Modules, Original/Jq/Snip.Jq.Evaluator.UnitTests/Modules]
requirement: none
created: 2026-12-18
completed: 2026-12-24
---
# BL-306 — Give jq's $__loc__ the module file's path inside an imported or included module

## Goal

`$__loc__` written in a module gives that module's file path, as jq-1.8.2 does.

## Context

Measured on the pinned jq-1.8.2: `lib/loc.jq` holding `def f: $__loc__;` makes `jq -n -c -L lib 'import "loc" as l; l::f'` print `{"file":"<the module's full path>","line":1}`. Snip's parser builds `JqLocation` with only a line, and `JqInterpreter.Values` always says `<top-level>` (BL-215, ADR-0146 Consequences). The linker (`Modules/JqModuleLinker`) knows each module's path when it parses it.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only $__loc__ written inside a module shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test in Snip.Jq.Evaluator.UnitTests/Modules pins `{"file":"/lib/loc.jq","line":1}` for `$__loc__` in a module on the fake disk, and `<top-level>` in the main program still.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only $__loc__ written inside a module shows it.
