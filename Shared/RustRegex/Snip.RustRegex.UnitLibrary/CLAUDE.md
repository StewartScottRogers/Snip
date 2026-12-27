# Snip.RustRegex.UnitLibrary

Translates a pattern in the syntax of the Rust `regex` crate, which fd and ripgrep both use, to a .NET
regular expression that matches the same text (ADR-0031). `RustRegexTranslator.Translate` returns a
`TranslationBuffer` that maps a .NET error offset back into the pattern; what the regex crate refuses
and .NET would accept raises `RegexSyntaxException` with the crate's own reason and spans. `RegexFaultLocator.Locate` finds the crate's reason and caret span for a pattern .NET refuses, from
.NET's error kind and offset, for fd and ripgrep alike (BL-074). Each port keeps
its own error wording (fd's `FdRegexErrorText` in `Snip.Fd.UnitLibrary`, ripgrep's `RegexErrorText` in
`Snip.Ripgrep.Matcher.UnitLibrary`; ADR-0026, ADR-0029).

.NET reads a character past U+FFFF as two. `Translate` writes a class that names one as choices of surrogate pairs (`SurrogatePairs`), which `snip find` matches with;
`TranslateKeepingCharactersWhole` writes it as `\U0001F600`, for `snip search` to put something else in its place (ADR-0431).

.NET's `\w` leaves out 392 of the crate's word characters. `Translate` writes them in (`RustWordCharacters`); `TranslateKeepingWordClasses`, for `snip search`,
leaves `\w` as it is, and `Snip.Ripgrep.Matcher` writes it for the text that needs it (ADR-0435).

`Structure/` reads a pattern without building a regular expression, and gives its parts simplified as the regex crate does (`RustPattern`).
`RustCompiledSize` works out from them how many bytes the crate would take (ADR-0352). Its numbers were measured with rg 16.0.0; the crate's
source was not read, and its licence is not recorded, so do not read it. fd takes nothing for a capture group (`countsCaptures: false`, ADR-0486). Time and memory must grow no faster than the pattern's length,
and nothing may call itself once per nested part before `TooDeep` is known to be null: patterns can be hostile.
A caller asks `RustPattern.FindNestingRefusal` after `Translate` and before compiling: the crate names an error of syntax before one of depth (ADR-0373).
`PatternExcerpt` shows the pattern in an error, on one line or several.

`CaseFolding` is the table of the letters that are one when case is ignored, and `CaseFoldingRewriter` writes it into an expression, which is then compiled without
`IgnoreCase` (ADR-0034, ADR-0501); `ClassSubtraction` takes characters out of a class. All three were `Snip.Ripgrep.Matcher`'s.

`Simulation/` finds the matches of a translated expression that repeats what can match no text, such as `(?:a|)+`, which .NET matches otherwise than the
regex crate or fails on (ADR-0385). `snip find` also gives it what .NET's linear engine refuses (ADR-0495). It reads the .NET expression through
`PatternAtomReader`, so a new construct in the translated expressions must be read there too.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

Moved here from `Snip.Fd.Filters.UnitLibrary` (BL-057). A shared layer: a change here reaches every
port that uses it, so make it its own task. Every reason and span pinned in the tests was measured
with the pinned upstream binary.
