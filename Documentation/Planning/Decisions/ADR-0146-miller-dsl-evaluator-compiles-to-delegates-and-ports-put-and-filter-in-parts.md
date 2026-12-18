# ADR-0146 — Miller's DSL evaluator compiles to delegates, and put and filter are ported in parts

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-175)

## Context

`Snip.Miller.Dsl.Evaluator` runs the programs `Snip.Miller.Dsl.Parser` parses, with the built-in
functions of `Snip.Miller.Dsl.Functions`, and holds the `put` and `filter` verbs (ADR-0075). Miller is
BSD-2-Clause, so mlr 6.24.0's `pkg/dsl/cst`, `pkg/runtime` and `pkg/transformers/put_or_filter.go`
may be translated; every output, message and exit code was measured on the pinned binary. The whole
of BL-175 (every statement kind, emit in all its forms, redirects, warnings, strict mode, function
literals) is more than one task can deliver under the gates.

## Decision

- **Compile to delegates.** As Go's CST builder turns the AST into evaluable and executable nodes,
  `DslCompiler` turns each node into a `DslEvaluable` or `DslExecutable` delegate, chosen from
  dictionaries keyed by node type, so no method grows past the complexity gate.
- **Two kinds of runtime failure, as Go.** A statement's returned `error` is a `DslRuntimeException`:
  inside a `func` it makes the function return an error value; at top level it stops the verb with
  `mlr: ` and the message. Go's `os.Exit(1)` is a `MillerDslException`, never caught by a function.
- **Output before a fatal error.** mlr writes records and print text in batches of 500 records; an
  `os.Exit(1)` during a batch loses it, while a statement's returned error first flushes what was
  written. `MillerDslException.WritesEarlierOutput` tells the host which happened.
- **Go panics are not copied.** Where mlr 6.24.0 panics with a Go stack trace (`$[[1]]`, `$[[[1]]]`
  and `NF` read in a subroutine an `end` block calls, `put "'"`), snip gives absent or the parse error
  instead: a stack trace is not behaviour a user relies on.
- **mlr's own quirks are kept.** `continue` outside a loop says `break statements are only valid
  within for/do/while loops`, as mlr does.
- **Ported in parts.** This task delivers the evaluator (assignments, absent and empty rules,
  begin/end blocks, out-of-stream variables, locals and their types, every control-flow statement,
  user functions and subroutines, unset, the `filter` statement, print/printn/eprint/eprintn, ENV,
  the context variables, M_PI, M_E and the separators) and the flags `-f -e -s -x -q -S -F -v -p
  -E -X -d -D --explain -h`. The rest is answered with `mlr: the DSL's <node> is not yet ported to
  snip.` (or `option "-w" is not yet ported to snip`), exit 1, and each part has a Backlog task:
  emit/emitp/emitf/emit1; tee, dump, edump and print redirects with the main-writer flags; `-w`,
  `-W`, `-z` and the ` at DSL expression line L column C` suffix of condition errors (the parser
  keeps no token positions yet); function literals and funct values.

## Consequences

- The measured tests (`DslPutMeasuredTests`, `DslEndBlockMeasuredTests`, `DslFilterMeasuredTests`,
  `DslVerbsTests`) run whole programs through the verbs and compare with mlr's answer;
  `DslConditionErrorMeasuredTests` compares the condition errors with the location suffix taken off.
- Until the parts land, programs using them fail rather than give wrong output.
