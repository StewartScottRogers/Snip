# Snip.Jq.Lexer.UnitLibrary

Tokenising jq programs. Part of the jq port behind `snip json`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## How it follows jq-1.8.2's `src/lexer.l`

- `JqLexer.Tokenize` scans the program's UTF-8 bytes, as flex does: the longest match wins, the earlier rule on a tie (`as` is a keyword, `asx` an identifier; `$__loc__` is `Location`, `$__loc__x` a binding). `JqScanner` keeps flex's start-condition stack (`JqScannerState`), so a closer that closes nothing open, or the wrong bracket, is an `InvalidCharacter` token, and `)` inside `\(` ends the interpolation.
- Offsets, lines and columns are in bytes, lines counted at each line feed (measured: `"é" ~` puts `~` at column 6). A non-ASCII byte outside a string is one `InvalidCharacter` per byte.
- `EndOfFile` carries the span of the token before it, which is where jq's parser reports `unexpected end of file`.
- A run of escapes is decoded as jq does, by parsing it as a JSON string (`JqStringEscapes`, from jv_parse's string rules): an error keeps jv_parse's message, line and column (`Invalid escape at line 1, column 4 (while parsing '"\q"')`). A lone low surrogate decodes to U+FFFD.
- `JqLexResult.LexicalError` is the first of: an invalid character (`syntax error, unexpected INVALID_CHARACTER`), an escape error, or the end of the program inside a string (`syntax error, unexpected end of file`). The parser appends what it expected.
