# Snip.DotNetRegex.UnitLibrary

Reads and rewrites regular expressions written for .NET. A shared layer: `snip search`, `snip json` and `snip find` use it, so make a change here its own task.

- `PatternAtomReader` splits a valid expression into its pieces, which together are all of it: `PatternToken`, with a `PatternAtom` for what matches a character or an anchor. The
  options each port passes may include `(?x)`. An expression .NET would refuse can throw: compile it first.
- `BoundaryRepetitionRewriter` writes `[^a-z]+` before `\b`, and `\W+`, `\D+` and `-+` before `\B`, so that .NET's engine that backtracks gives characters back
  (ADR-0441). The result matches the same text, so it is safe inside look-arounds, atomic groups and conditionals.

Everything here is about .NET's own `\w`, `\d` and `\b`. What Rust's regex crate or Oniguruma means by them belongs in the port, or in `Snip.RustRegex`,
which writes the expression before it comes here.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
