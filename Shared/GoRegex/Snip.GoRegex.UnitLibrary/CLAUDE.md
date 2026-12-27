# Snip.GoRegex.UnitLibrary

Go's `regexp` package behind .NET's `Regex` type, for the upstreams written in Go: gdu and fzf (Go 1.27) and Miller (Go 1.26).
`CompiledGoRegex` accepts and refuses what Go does, with Go's messages (`GoRegexSyntaxException`), and finds Go's
leftmost-first match and groups (ADR-0263).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- `GoRegexParser` reads the pattern into `GoRegexNode`s, `GoRegexCompiler` turns those into a `GoRegexProgram`, and
  `GoRegexMachine` runs it: Go's `syntax.Parse`, `syntax.Compile` and `exec.go`'s NFA, in that order.
- Patterns and texts are untrusted. Matching takes time in proportion to text and program, and nothing may recurse as
  deep as a pattern is long: a new recursion needs a guard, as in `GoRegexCompiler.Compile`, and a row in
  `IsMatch_DeepPatternOnASmallStack_IsAnswered`.
- A program with more than 16 groups runs once without noting groups and, only for a match, a second time to note them. Threads
  share their notes (`GoRegexCaptures`), never copy them, and no states are cached (ADR-0458). `GoRegexMachineTests` compares
  every change to the machine with `GoRegexCopyingMachine`, Go's machine translated plainly: leave that one as it is.
- `GoRegexVersion` holds the only difference between the two Go releases, which Unicode scripts `\p{...}` names.
- `GoRegexScripts` is Go 1.27.4's data, and categories are .NET's Unicode 16, so a code point assigned since Unicode 15
  can be read differently from mlr 6.24.0.
- Not mirrored: Go's limit of 32 million class ranges in one pattern. Its nesting limit is off by a level or two where
  Go factors the common start out of alternatives.
- Translated from Go's `src/regexp` and `src/unicode/tables.go`, under the BSD 3-Clause licence: `Copyright 2009 The Go
  Authors.` Whatever ships this library carries that notice, the three conditions and the disclaimer.
- A shared layer: a change reaches three ports, so make it its own task. Measure with the pinned gdu, fzf or mlr first.
