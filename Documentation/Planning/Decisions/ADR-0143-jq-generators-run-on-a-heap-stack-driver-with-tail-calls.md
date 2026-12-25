# ADR-0143: jq's generators run on a heap-stack driver, with tail calls

- Status: Accepted; amended by ADR-0412 (sources no longer run nested on the thread's stack)
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-300)

## Context

ADR-0116 ran every jq node as a nested C# iterator. Each step of a recursive jq generator added a
level of nested `MoveNext` frames, so the depth was bounded by the thread's stack, and every output
passed up through every level (quadratic time). BL-242 measured on Windows, default stack: `repeat`
overflowed at about 10,000 steps; `range/3`, `until`, `while` and a function calling itself in tail
position at about 3,000. jq-1.8.2 runs each of them for 1,000,000 steps in under 3 s (measured with
the pinned binary, BL-300). A .NET stack overflow cannot be caught: it ends the process, which for
`snip-mcp` is the server. jq gets there because its bytecode interpreter keeps its fork stack on the
heap and turns a call in tail position into a jump (src/execute.c, MIT, BL-026).

## Decision

1. **A generator is an object a driver steps.** `JqGenerator<T>` (for values, tracked paths and
   scopes) has one method, `Next`, which returns a `JqStep<T>`: an output (`Yield`), its last output
   (`YieldLast`), the end (`Done`), another generator to run to its end before resuming (`Push`), or
   another generator whose outputs are all that remain (`Tail`). Making a generator evaluates
   nothing; all evaluation, and so every jq error, happens in `Next`.
2. **The driver keeps the stack on the heap.** `JqDriver<T>` steps the generator on top of a stack
   it holds: `Push` stacks the new generator, `Tail` replaces the top, `Done` and `YieldLast` pop.
   A jq error drops generators from the top until one recovers it: `try` (`JqCatchingGenerator`)
   replaces itself with its handler, `label` (`JqBreakableGenerator`) ends on its own break token.
   Outputs leave the driver as they are made, so an error raised by whatever consumes them is never
   offered to a `try` inside, as ADR-0116 measured.
3. **Tail calls are known by the last output.** A node shaped like `a | b` (`JqFlatMap`: pipes,
   `if`, a call's argument bindings, `as`) runs its source on a driver of its own and the generator
   made from each output on the outer one, pushed, except the one made from the source's last
   output, which replaces the node (`Tail`). A source knows its last output without looking ahead:
   `.`, constants, variables, the bindings of a call with no value parameters and of `$x` patterns
   are single outputs; operators and C builtins give the last combination of their operands'
   outputs as last (`JqCombinationOutputs`); `a, b` pushes `a` and becomes `b`. Looking ahead would
   move `input`, `debug` and errors earlier than jq runs them, so nothing looks ahead.
4. **Both modes.** `JqInterpreter` and `JqPathEvaluator` build the same generators (path mode over
   `JqTrackedValue`), so `path(...)` follows builtin.jq's recursive definitions in constant stack.
   builtin.jq's definitions stay jq's own text in `Prelude/JqPrelude`; no builtin is special-cased.
5. **No bigger thread stack.** The fix is the evaluation model; no host runs the evaluation on a
   thread with a larger stack, which would only move the limit.

## Measured

On a thread with .NET's default stack (the unit tests `JqDriverTests` and
`JqPathEvaluatorTests.Recursion`): `[limit(1000000; repeat(1))] | length`,
`last(range(0; 1000000; 1))`, `0 | until(. >= 1000000; . + 1)`,
`last(0 | while(. < 1000000; . + 1))`,
`last(0 | recurse(if . < 1000000 then . + 1 else empty end))` and
`def f: if . >= 1000000 then . else (. + 1 | f) end; 0 | f` give jq-1.8.2's outputs, each in a few
seconds, linear in the steps; the same generators inside `path(...)` at 100,000 steps give jq's last
paths. The heap stack stays constant for these: every recursive step is a tail.

## Still bounded by the thread's stack

Nothing below holds since ADR-0412, which put these on the heap too; it is kept as the state this decision left.

Recursion that is not in tail position, where a node consumes the recursive call's outputs itself:
an operand of an operator or a C builtin's argument (`def f: if . == 0 then 0 else (. - 1 | f) + 1
end`), array, object and string construction (`[f]`), the left side of a pipe, an `if` condition,
the source of `as`, `reduce` and `foreach` and their updates, `and`, `or` and `//`, `path(f)`,
`getpath`, `last(f)` and `limit`'s generator. Each such level nests one driver on the thread's
stack. Measured for the `(. - 1 | f) + 1` program above on a default-stack thread, Release build:
1,000 levels run, 1,500 overflow (the iterator engine before this decision managed 700 and
overflowed at 1,000); jq-1.8.2 runs it at 1,000,000. `..` and the value operations that walk a
value (comparison, `tojson`) recurse on the depth of the value, not of the program. Lifting these
needs the consuming nodes to continue on the heap stack too, a follow-up task.

## Consequences

- A host can run a long-running recursive generator without a dedicated thread; BL-221 needs no
  stack-size workaround for the cases above.
- The engine allocates a few small objects per step (generators and sub-drivers); the million-step
  programs run in about 1 to 4 s in a Release build, against jq's 1 to 3 s.
- A new node evaluator returns a generator; one that runs no jq recursion of its own may wrap a C#
  iterator in `JqEnumeratedOutputs`, whose sub-evaluations each run on a driver of their own.
