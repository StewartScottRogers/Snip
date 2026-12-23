# Snip.Ripgrep.Matcher.UnitLibrary

Pattern matching over the BCL regex: literals, word and line modes, case rules, multiple patterns. Part of the ripgrep port behind `snip search`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

`RipgrepMatcher.Build` takes `MatcherOptions` (-e/-f patterns, -F, -w, -x, -s/-i/-S, -v, -U,
--multiline-dotall, --no-unicode, --crlf, --null-data, -P) and raises `RipgrepPatternException` with
rg's own error text. Default-engine patterns go through `Snip.RustRegex` (ADR-0031); -P patterns go to
.NET with only their capture groups rewritten (ADR-0034). `CaptureGroups` makes .NET number the groups in the order they open,
as both of rg's engines do: .NET alone numbers unnamed groups first. Every expected match and error text in the tests is measured with rg 16.0.0.

`CompiledPattern` chooses between .NET's two regex engines and bounds the time (ADR-0301). Never take the position of a match from
`RegexOptions.NonBacktracking` alone: it passes over some. `NamedTerminator` decides what line by line refuses and when `-U`
searches a file as one text.
