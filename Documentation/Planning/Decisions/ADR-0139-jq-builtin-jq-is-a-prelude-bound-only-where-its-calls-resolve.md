# ADR-0139: jq's builtin.jq is a prelude, bound only where its calls resolve

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-241)

## Context

BL-241 ports jq-1.8.2's src/builtin.jq (MIT) into `Snip.Jq.Evaluator`. Path mode follows only calls
into jq-defined functions (BL-239), so `path(first(.a, .b))`, `path(limit(2; .[]))` and
`path(.[] | select(. > 1))` work only if those builtins are jq definitions, as in jq. Several of
them call C builtins (`_sort_by_impl`, `isinfinite`, `has`, `_strindices`) that only a host's
catalogue provides, and the engine is compiled against catalogues as small as an empty one in its
own tests. Part of builtin.jq belongs to other tasks: the string and regex family
(Snip.Jq.Builtins.Strings), the path family (Paths), the date family (Dates) and `abs` (Math).

## Decision

1. **A prelude in jq.** `Prelude/JqPrelude` holds builtin.jq's definitions as builtin.jq writes
   them, in its order, less those another part of the port owns: `halt_error/0` (a C builtin),
   `error/1`, `inputs` and `debug/1` (engine intrinsics), `_assign` and `_modify` (path mode), and
   the Strings, Paths, Dates and Math families above. It is parsed once.
2. **Bound where it resolves.** For each compile, the compiler resolves the prelude's definitions in
   order against the engine's intrinsics and the catalogue, and keeps each one whose calls all reach
   them or an earlier kept definition. A program then sees those definitions before its own, so its
   own `def map(f): ...` shadows the prelude's, as in jq. A definition whose C builtin the host did
   not register (`sort_by` with no `_sort_by_impl`) is left out, so calling it is jq's
   `sort_by/1 is not defined` compile error rather than a failure while running.
3. **The two C pieces builtin.jq leans on.** `_strindices` (`jv_string_indexes`: code point offsets,
   overlapping matches) joins the core builtins in `Core/`, since `indices`, `index` and `rindex`
   call it. `last/1` is bytecoded in builtin.c, not defined in builtin.jq; it becomes an engine
   intrinsic beside `range/2`, so `path(last(.[]))` is an invalid path as in jq-1.8.2.
4. **`builtins` is unchanged.** It already lists each definition once, from the measured list.

## Consequences

- The Strings, Paths and Dates tasks add their own builtin.jq definitions; those that must be
  path-capable (`paths`, `del`, `pick`) are jq definitions too, and can join the prelude.
- The goal list for BL-241 named `isvalid`; jq-1.8.2 has no `isvalid` (`isvalid/1 is not defined`,
  measured), so nothing is added for it.
- builtin.jq's recursive generators (`while`, `until`, `repeat`, `range/3`, `recurse`) nest one
  generator per step in the engine, which has no tail calls; very long runs are bounded by the
  stack, a property of the engine rather than of the prelude.
