---
id: BL-237
title: Fold jq constants for object-key and module-metadata checks in Snip.Jq.Parser
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-213]
touches: [Original/Jq/Snip.Jq.Parser.UnitLibrary/JqGrammarActions.cs, Original/Jq/Snip.Jq.Parser.UnitLibrary/Syntax, Original/Jq/Snip.Jq.Parser.UnitTests/JqParserConstantTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-237 — Fold jq constants for object-key and module-metadata checks in Snip.Jq.Parser

## Goal

Snip.Jq.Parser reports jq-1.8.2's object-key and module-metadata errors for every constant jq's parser folds, not only literals.

## Context

Filed by BL-213 (ADR-0097). `JqGrammarActions.ObjectKey` and `ModuleMetadata` treat literal numbers, `true`, `false`, `null`, uninterpolated strings, arrays of constants and objects of constant entries as constants. jq's parser also constant-folds arithmetic and comparisons (`constant_fold` in src/parser.y: `{(1+1):1}` gives `Cannot use number (2) as object key`), treats `[1]` and `{}` keys as constants (`Cannot use array ([1]) as object key`, `Cannot use object ({}) as object key`), and dumps a number key in decNumber's canonical form truncated to 29 bytes by `jv_dump_string_trunc` (`{(1e3):1}` gives `(1E+3)`, `{(1.10):1}` keeps `(1.10)`). All measured with the pinned jq-1.8.2 binary on 2026-12-17. Dumping and folding need jq's value model: ADR-0081 lets Parser reference only Lexer, so decide (ADR) whether Parser references Snip.Jq.Json or the check moves to the Evaluator's compile step, and say so here before the first edit.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- 2026-12-23 (found by BL-680): jq drops an unused definition before the check, so `module def a: 1; 2; .` reports `Module metadata must be an object` where Snip reports `Module metadata must be constant`.

Closed by BL-928 without building it, by the rule of ADR-0395: only an invalid key, or module metadata that is computed, shows it, and the words of the error differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `{(1+1):1}`, `{([1]):1}`, `{({}):1}`, `{(1e3):1}` and `{(1.10):1}` report jq's message, line, column and caret, pinned by unit tests in JqParserConstantTests.cs.
- `module {a: (1+1)}; .` parses as jq does (constant metadata), pinned by a unit test.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Parser.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only an invalid key, or module metadata that is computed, shows it, and the words of the error differ.
