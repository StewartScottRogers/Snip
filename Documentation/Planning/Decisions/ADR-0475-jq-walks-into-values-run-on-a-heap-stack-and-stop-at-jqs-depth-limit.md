# ADR-0475: jq's walks into values run on a heap stack and stop at jq's depth limit

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-948)
- Amends ADR-0412 (which left these walks on the thread's stack)

## Context

Comparing, `contains`, merging objects and editing at a path recursed on the thread's stack as deep as the value or the
path. A few million levels ended the process with a StackOverflowException, which nothing can catch, a host of the .NET
API included. Measured on 2026-12-26 with jq-1.8.2: each of these raises its own jq error, which `try` catches, past
10,000 levels.

| Operation | Error | Level counted |
|---|---|---|
| `==`, `!=`, array `-`, `index` | `Equality check too deep` | values given are 0; `-` and `index` compare elements, so arrays answer to 10,001 |
| `<`, `sort`, `unique`, `min`, `group_by`, `bsearch` | `Comparison too deep` | an object's keys are one level as an array and one more as strings |
| `contains` | `Containment check too deep` | looking through an array's elements is no level of its own |
| `*` on objects | `Object merge too deep` | only two objects under one key are a level |
| `getpath`, `setpath`, `delpaths`, assignments | `Path too deep` | keys in the path; `\|=` and `+=` set at `[0] + $p`, so theirs end one key sooner |

`==` answers for one array or object compared with itself at any depth, without looking into it; `<` and `contains` do not.
It also goes through the left object's keys in their order and compares the sizes last.

## Decision

1. Each walk keeps its place on a heap stack, so the limit is reached on a thread of any stack size.
2. `JqDepthLimit` holds the limit; each walk raises jq's message.
3. Equality is its own walk, `JqValueEquality` (`jv_equal`), apart from ordering, `JqValueOrder` (`jv_cmp`), because jq
   gives them different answers: the limit, the shortcut for one value compared with itself (`[nan] as $a | $a == $a`
   is true) and the order in which object members are looked at.

## Consequences

- No walk into a jq value can overflow the stack. Reading the nodes of a program still recurses on it.
- Which pairs a sort compares differs between jq's `qsort` and snip's merge sort, so an array in which only some
  elements are too deep to compare could raise in one and not the other.
