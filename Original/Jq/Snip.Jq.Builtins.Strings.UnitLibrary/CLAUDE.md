# Snip.Jq.Builtins.Strings.UnitLibrary

jq-1.8.2's string, format and regex C builtins, registered by `JqStringBuiltins.Register(catalogue)`:
`startswith`, `endswith`, `split/1`, `trim`, `ltrim`, `rtrim`, `format` (behind `@text` `@json` `@csv`
`@tsv` `@html` `@uri` `@urid` `@sh` `@base64` `@base64d`; jq-1.8.2 has no `@base32`) and `_match_impl`.
Part of the jq port behind `snip json`.

- builtin.jq's definitions over them (`join`, `ltrimstr`, `rtrimstr`, `trimstr`, `match`, `test`,
  `capture`, `scan`, `splits`, `split/2`, `sub`, `gsub`, `ascii_downcase`, `ascii_upcase`) live in
  Snip.Jq.Evaluator's `Prelude/JqPrelude.cs` and bind once these builtins are registered (ADR-0139).
  `tojson`, `fromjson`, `tostring`, `explode`, `implode` are core builtins (Snip.Jq.Evaluator `Core/`).
- `Formats/`: one static class per format family; `JqStringEscaping` is builtin.c's `escape_string`.
- `Oniguruma/`: jq compiles regexes with Oniguruma (Perl_NG syntax); `JqOnigurumaPattern` translates a
  pattern into .NET (`JqPatternReader`/`JqPatternWriter` and the Escapes, Classes, Groups, Quantifiers
  and Properties parts), `JqCompiledRegex` caches it, `JqRegexSearch` is f_match's search loop
  (including empty matches inside a character's UTF-8 bytes) and `JqMatchObjects` builds jq's match
  objects. ADR-0147 records the translation and every known difference; a new one gets a test and a
  line there.
- Tests run whole programs through `StringsProgramRunner` (core + string builtins); every expected
  answer was measured with the pinned jq-1.8.2 binary.

- `JqCompiledRegex` writes `[^a-z]+` before `\b`, and the like, another way for .NET (`Snip.DotNetRegex`, ADR-0441).
- Ask a `JqCompiledRegex` only through `JqRegexPatience`, which can stop a slow match (ADR-0439) and turns a failure of .NET's engine into a
  `Regex failure:` error (ADR-0449).
- `JqPatternWriter` writes a lazy repetition of what can match no text, such as `(?:a?)+?`, another way for .NET (ADR-0449), with `LazyRepetitionRewriter` and `EmptyMatchTracker` of `Snip.DotNetRegex` (ADR-0483). Whatever writes a piece that can match
  no text says so with `mayBeEmpty`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.
