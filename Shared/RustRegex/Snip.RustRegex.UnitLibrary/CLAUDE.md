# Snip.RustRegex.UnitLibrary

Translates a pattern in the syntax of the Rust `regex` crate, which fd and ripgrep both use, to a .NET
regular expression that matches the same text (ADR-0031). `RustRegexTranslator.Translate` returns a
`TranslationBuffer` that maps a .NET error offset back into the pattern; what the regex crate refuses
and .NET would accept raises `RegexSyntaxException` with the crate's own reason and spans. Each port keeps
its own error wording (fd's is `FdRegexErrorText` in `Snip.Fd.UnitLibrary`, ADR-0026, ADR-0029).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

Moved here from `Snip.Fd.Filters.UnitLibrary` (BL-057). A shared layer: a change here reaches every
port that uses it, so make it its own task. Every reason and span pinned in the tests was measured
with the pinned upstream binary.
