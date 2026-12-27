# Snip.Ripgrep.Matcher.UnitLibrary

Pattern matching over the BCL regex: literals, word and line modes, case rules, multiple patterns. Part of the ripgrep port behind `snip search`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

`RipgrepMatcher.Build` takes `MatcherOptions` (-e/-f patterns, -F, -w, -x, -s/-i/-S, -v, -U,
--multiline-dotall, --no-unicode, --crlf, --null-data, -P) and raises `RipgrepPatternException` with
rg's own error text. Default-engine patterns go through `Snip.RustRegex` (ADR-0031), and `CaptureGroups`
makes .NET number their groups in the order they open, as rg does: .NET alone numbers unnamed groups first. Every expected match and error text in the tests is measured with rg 16.0.0.

`LineTerminatorRewriter` gives `^`, `$`, `.` and, under `--crlf` line by line, every class ripgrep's view of what ends a line. The caller leaves a carriage return
and line feed out of a line together (`LineText` in the searcher), or `^$` would match after the carriage return of every line. `AsciiRewriter` is for `--no-unicode`.

`Pcre2/` reads -P patterns (ADR-0034): `Pcre2PatternReader` to nodes, `Pcre2Checks` in PCRE2's order, `Pcre2ExpressionWriter` to a new .NET
expression. Never copy a part of the pattern into the expression: .NET reads much of PCRE2's syntax as something else without an error. What
.NET cannot match as PCRE2 does is refused with `Pcre2Fault.Unsupported`, never approximated. PCRE2's source was not read: measure rg.

Which letters are one when case is ignored comes from the table in `CaseFolding`, never from .NET (`RegexOptions.IgnoreCase`, `char.ToUpperInvariant`), which leaves
some out and answers otherwise in the built snip than in unit tests (ADR-0034). `CaseFoldingRewriter` applies it to the default engine's expressions, and
`Pcre2Characters.Fold` and `BackReferenceText` to those of -P. Only patterns that turn Unicode off are still compiled with `IgnoreCase` (BL-505).

`PatternLimits` refuses what rg's engine does of a valid pattern: a NUL that no match can hold, what ends a line (`NamedTerminator`), parts
too deep in one another, and a compiled size over `--regex-size-limit` (ADR-0352). It works on `Snip.RustRegex.Structure`, not on the
expression, and before .NET compiles anything: a pattern can be hostile, so keep that order.

Every text to match is a `SearchedText`. Bytes that are not UTF-8 are U+FFFF in it, and no pattern of characters matches them: for such
text `InvalidTextRewriter` makes a second expression. The number of characters is what .NET's own decoding gives, on which byte offsets depend.

`Supplementary/` makes a character past U+FFFF match as one: in such text, and in an expression of its own, one surrogate stands for each (ADR-0431). It reads
the expression before every other rewriter, so what those write must keep these surrogates. `RustExpressions` holds the expression for each kind of text.

.NET's `\w` and `\b` leave out some word characters. Text that holds one (`OtherWordCharacters`) has an expression of its own, by `WordRewriter`, in which `\b` is a
look-around, so that `CompiledPattern` simulates it when backtracking takes too long (ADR-0435). All other text keeps .NET's `\w` and speed.

.NET's engine that backtracks gives back no character of `[^a-z]+` before `\b`, nor of `\W+`, `\D+` and `-+` before `\B`: `BoundaryRepetitionRewriter`, in `Snip.DotNetRegex` with `PatternAtomReader`, writes such
classes another way for that engine only (ADR-0441).

`Simulation/` finds the matches of a default-engine expression that repeats what can match no text, such as `(?:a|)+`, which .NET matches
otherwise than rg or fails on (ADR-0385). It reads the expression .NET would compile, through `PatternAtomReader`, so a new construct
in the expressions must be read there too.

`CompiledPattern` chooses between .NET's two regex engines and the simulation, and bounds the time (ADR-0301). Never take the position of a match from
`RegexOptions.NonBacktracking` alone: it passes over some. `NamedTerminator` also decides when `-U` searches a file as one text.

`PlainTexts/` searches for 1,000 or more plain texts without an expression (ADR-0456): an Aho-Corasick automaton of the texts written backward, which gives at
each place the text first in the list, not the longest. It takes no `-w`, `-x`, `-P` or `--no-unicode`. Keep it linear, without recursion, and cancellable: the list can be hostile.
