# ADR-0439 — snip json looks at its cancellation at every step and inside each long operation

- **Status:** Accepted
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-820)

## Context

No jq project read `SnipInvocation.Cancellation`, so `last(repeat(1))` ran until its process ended. ADR-0381 says how a cancelled run ends;
`snip json` follows it. jq has nothing to match here. What is particular to jq is that a program may come from somebody who wants it not to end:

- One operation can last for ever without a step of the evaluator. Values share their parts, so `reduce range(60) as $i (0; [., .])` is small in
  memory, but whatever walks through it (`==`, `sort`, `contains`, `*`, `tojson`, an error message) takes 2^60 steps.
- .NET cannot stop a regular expression at work, only give it a time limit, and nothing can stop a function of the C library:
  `jn(2e9; 1e9)` took more than a minute.
- jq programs catch errors, with `try`, `?`, `//` and `?//`.

## Decision

1. **The evaluator looks at every step** (`JqDriver<T>.Run`), at the token in `JqRunContext`.
2. **No program can catch it.** It is an `OperationCanceledException`, and everything in jq that recovers catches `JqError` only.
3. **An operation that may take long takes the token as an argument.** A builtin derives from `JqCancellableBuiltin`; the others keep the short
   `Invoke`. Comparing, sorting, arithmetic, indexing, dumping and parsing look once for each element. There is no ambient token.
4. **A text is searched a part at a time** (`JqTextSearch`), only in a run that can be cancelled.
5. **A regular expression gets 100 ms,** which nearly every match keeps. After that it is asked again on a thread of its own, each time with twice the
   limit. A cancelled run leaves that thread behind, and the match ends at its limit. Without a token that can be cancelled there is no limit.
6. **`jn` and `yn` of an order of 50,000 or more** are called on a thread of their own too, which ends with the function.
7. **An error dumps only what it shows** of a value, and `JqError` makes its message when it is asked for. A caught error costs nothing then.

## Consequences

- With `CancellationToken.None`, as at the console, no thread, limit or part is used, and the output is the same.
- A match that takes longer than 100 ms is begun again, so it takes up to about three times as long in the API and the MCP server.
- A left-behind match or `jn` uses a processor until it ends: a match for at most about as long as the run had already waited for it.
- What takes time in line with a value that is in memory already, such as `length` of a long string, is not interrupted. It ends by itself.
- A new builtin that walks into its input, or whose work grows faster than it, derives from `JqCancellableBuiltin`.
