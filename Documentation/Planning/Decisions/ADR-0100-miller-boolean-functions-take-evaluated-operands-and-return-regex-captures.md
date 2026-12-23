# ADR-0100 — Miller's boolean functions take evaluated operands and return regex captures

- **Status:** Accepted; what it says of .NET's regular expressions is replaced by ADR-0263
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-190)

## Context

mlr 6.24.0 implements `&&`, `||`, `??`, `???` and `?:` as short-circuiting CST nodes
(`pkg/dsl/cst/builtin_functions.go`), not as plain functions, and `=~` / `!=~` return a captures
array the CST keeps for `"\1"` in later statements. Snip's function contract (ADR-0084) is a
`MillerFunction` that receives evaluated argument values and returns one value. Its regexes run on
Go's RE2; .NET's `Regex` is the only engine the BCL has.

## Decision

- Each operator is registered as a `MillerFunction` that, given both (or all three) operand values,
  gives exactly the value the CST node gives: the absent and empty rules of `LogicalANDOperatorNode`
  and `LogicalOROperatorNode`, `AbsentCoalesceOperatorNode` (absent only), `EmptyCoalesceOperatorNode`
  (absent or empty) and `StandardTernaryOperatorNode` (an error for a non-boolean condition).
  Skipping evaluation of the operand not needed is left to the evaluator, which may call
  `LogicalFunctions`, `SelectionFunctions` after evaluating only what Miller evaluates.
- Comparisons translate the disposition matrices of `pkg/bifs/cmp.go`; map equality uses the
  collating comparison of `pkg/mlrval/mlrval_cmp.go`, under which any two nested maps or arrays are
  alike (measured: `{"a":[1]} == {"a":[2]}` is true). Strings compare by UTF-8 bytes, as Go does.
- `RegexMatchFunctions.Match` and `DoesNotMatch` return a `MillerRegexMatchResult`: the value and the
  ten captures `\0`..`\9` (null when no match was tried). The registered functions return only the
  value; the evaluator calls these methods directly to keep the captures.
- The regex operand is compiled with `CompileMillerRegex`'s syntax (`"..."`, `"..."i`, `/.../`,
  `/.../i`). A regex literal reaches the function with its quotes, as Miller's CST passes it
  (measured: `"abc" =~ "/b/"` is false as a literal and true as a variable).
- A regex that does not parse throws `MillerRegexParseException` with Go's message where it is
  mapped (the same mapping as `GoRegex` in Snip.Miller.Formats), for mlr's exit 1.
- A map or array on the left of `=~` matches against its multi-line JSON text, written by
  `MillerValueText` as mlr 6.24.0 writes it (measured).

## Consequences

- Where .NET's regex syntax differs from RE2 (`\d` matching non-ASCII digits, `$` before a final
  newline, named groups numbered after unnamed ones), snip follows .NET.
- `[1, !1] == [1, !1]` stops mlr 6.24.0 with an internal coding error; snip gave false until BL-570, and now stops
  the same way: `MillerArrayComparisonException` carries mlr's line to the evaluator, which exits 1.
