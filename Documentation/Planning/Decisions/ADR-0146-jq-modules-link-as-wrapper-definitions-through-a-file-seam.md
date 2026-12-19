# ADR-0146: jq's modules link as wrapper definitions through a file seam

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-215)

## Context

BL-215 ports jq-1.8.2's module system (src/linker.c, MIT) into `Snip.Jq.Evaluator`: `import`,
`include`, `import ... as $data`, `~/.jq`, `-L` search paths, `modulemeta`, `get_search_list`,
`get_prog_origin` and `get_jq_origin`. jq binds a library's bytecode into the program's block; the
port's engine runs a syntax tree over an immutable scope chain (ADR-0116, ADR-0143), which BL-300
was rewriting while this task ran, so the hooks into `Engine/` had to stay small. Measured on the
pinned binary: a module exports only its own definitions (`b::i` is undefined when `b` includes
`inc`); a later directive shadows an earlier one; an include shadows builtins and is shadowed by the
program's own definitions; an unreachable library definition's undefined names are never reported,
a reached one's are reported against the module's file, and none are when the main program has its
own undefined names; directives are processed last to first; `module not found` and `circular
import` end the importing file's linking with a count of 1 whatever it reported before; `JQ_LIBRARY_PATH` and
`JQ_ORIGIN` are not read from the environment.

## Decision

1. **Wrappers, not rebinding.** Each function a module exports becomes, in the importer, one
   definition named `alias::name` (`name` for `include`) whose parameters are hidden filter
   parameters `*0`, `*1`, ... and whose body rebuilds the module's own world (its data variables,
   its own imports' wrappers, its definitions up to the exported one) and calls the function with
   them. Value parameters still bind as the module's definition declares, so argument order and
   cartesian products are unchanged, and path mode follows the wrapper as any jq definition.
2. **Data as seeded variables.** Each data file's value is seeded once in the root scope under a
   hidden name `*data-N`; the main program's `$alias::alias` and `$alias` are seeded too, and a
   module's are bound from the seed inside its wrappers.
3. **Errors only where reached.** Each module definition is resolved on its own resolver; its
   errors plus those of every earlier definition or linked function it calls are the errors of
   that definition. The engine's resolver records every call signature (`JqResolver.Calls`), and
   the compiler reports the errors of the linked functions the main program calls, only when the
   main program has none of its own. A call to a local function of the same name counts too, so
   this may report a library error jq would not: accepted, as rarer than the cost of exact
   binding.
4. **Hooks in `Engine/`.** `JqResolver.Calls`; `JqCompiler(catalogue, JqModuleSettings)` (the old
   constructor finds no module); `JqCompilation` takes the link (its messages render first and
   count apart, its definitions bind after the prelude, its seeds before everything).
5. **A file seam.** `IJqModuleFiles` (exists, realpath, read) and `JqModuleSettings` (search path,
   origins, home, newline) are given by the host; the evaluator never touches the disk. Text-mode
   translation on Windows and the `-L` realpath belong to the host's implementation.

## Consequences

- `$__loc__` inside a module still says `<top-level>` (jq gives the module's path): the parser's
  location node carries no file name.
- A hot function in a large module re-creates the module's closures on each call through its
  wrapper.
- `snip json` reaches none of this until the command wires a `JqCompiler` with real settings.
