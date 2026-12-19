# Snip.Jq.Builtins.Paths.UnitLibrary

jq-1.8.2's path builtins. Part of the jq port behind `snip json`.

- `JqPathBuiltins.Register(catalogue)` adds the C builtins `setpath/2` (`JqSetPathBuiltin`) and
  `delpaths/1` (`JqDelPathsBuiltin`), one `IJqBuiltin` per file, both over the evaluator's public
  `JqPathEditing` (jq's `jv_setpath`/`jv_delpaths`), so their results and errors are assignment's.
- `path/1` and `getpath/1` are engine intrinsics in Snip.Jq.Evaluator.
- The builtins jq-1.8.2 defines in builtin.jq - `del`, `paths/0`, `paths/1`, `pick`, `to_entries`,
  `from_entries`, `with_entries`, `tostream`, `fromstream`, `truncate_stream` - are jq definitions in
  the evaluator's `Prelude/JqPrelude.Source` (in builtin.jq's order), never C# here, so path mode can
  follow them as jq does (`path(del(.a))` is an invalid path; `pick(first(.a, .b))` works). They bind
  only when this library's builtins are registered.
- jq-1.8.2 has no `leaf_paths` and no `getpath/2`: both are compile errors, pinned in the tests.
- Tests (`Snip.Jq.Builtins.Paths.UnitTests`): one file per builtin, each row jq-1.8.2's measured
  `-c` output, run through `PathsProgramRunner` with the core and path builtins registered.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
