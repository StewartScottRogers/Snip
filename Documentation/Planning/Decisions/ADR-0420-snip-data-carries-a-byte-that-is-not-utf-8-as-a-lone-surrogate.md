# ADR-0420: snip data carries a byte that is not UTF-8 as a lone surrogate, from every input to every output

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-640)

## Context

mlr's text is bytes, .NET's is UTF-16. `snip data` read each byte that is not UTF-8 as U+FFFD, so a Latin-1 file lost its letters. ADR-0141 left
that until a port handles text as bytes. ADR-0242 already held such a byte of a separator as a lone surrogate, but input never held one.

Measured with mlr 6.24.0, on about 320 command lines compared byte for byte:

- Every reader but the JSON one keeps such a byte, and every writer writes it. **The JSON reader gives U+FFFD** for each one in a string.
  YAML output writes such a value as `!!binary`.
- A program's text is read with U+FFFD for each such byte, in every token, one column wide. The escape `"\xff"` gives the byte, and `put -v` shows the
  program's bytes as they are.
- `strlen` and substrings count each such byte as one character. Texts are ordered by their bytes. Digests, `hex_encode` and `base64_encode` take the bytes.
- `toupper`, `tolower`, `capitalize`, `case -s` and the folding of `sort -c` give U+FFFD; `case -u`, `-l` and `-t` keep the byte.
- A regular expression from data with such a byte is an error: ``error parsing regexp: invalid UTF-8: `...` ``.
- `utf8-to-latin1` writes the Latin-1 byte, and `latin1-to-utf8` reads it.

## Decision

**One encoding, `MillerTextEncoding` in `Snip.Miller.Records`, stands wherever bytes become Miller's text or text becomes bytes:** files, standard
streams, compressed input, other programs, separators, escapes and digests. It is UTF-8, but a byte that is part of no valid character is the lone
surrogate 0xDC00 above it (U+DC80 to U+DCFF, as in ADR-0242), and that is written as the byte. So bytes in are bytes out. Valid UTF-8 never gives
such a unit: `ED B2 80` is not valid, and is three bytes. Any other lone surrogate is written as U+FFFD.

- .NET's `DecoderFallback` may not give a lone surrogate, so the encoding has its own decoder and encoder around `System.Text.Unicode.Utf8`. A
  character may be cut anywhere by a read or a write.
- **`Snip.Console` is unchanged, and so are the other commands.** `MillerByteStreams` takes the stream under the reader or writer the console gives and
  puts Miller's encoding on it. ADR-0141's note on invalid UTF-8 stays true for the other commands that read text, and no longer holds for `snip data`.
- **Text that comes from an escape in JSON (`"\udc80"`) is no byte:** the JSON reader gives U+FFFD for it, as mlr's does.
- **The .NET API and the MCP server get text**, which cannot hold a byte: each is U+FFFD in it, as before. A Windows console takes text too. What a run writes to
  a file has the bytes, whoever started it. Text a .NET caller hands in with a lone U+DC80 to U+DCFF stands for that byte.
- **At a terminal** a byte 80 to 9F in a name or value is written as `\x9b`, because a terminal that is not in UTF-8 obeys it (ADR-0415).
  `--pass-terminal-escapes` writes the byte. BL-941 does this for NIDX and comments.
- **`-I` keeps such bytes, and refuses them only in JSON input,** where mlr replaces them in the user's file without a word. This keeps ADR-0329's rule that
  input is not lost silently.
- `template -t` keeps such a byte in a name, so ADR-0368's refusal is gone.

## Consequences

- Code that compares, folds, measures or quotes Miller's text must expect a lone surrogate. `Rune.GetRuneAt` throws on one, and ordinal order is not
  Go's: use `MillerTextEncoding.CompareBytes`, `Characters` and `WithoutLoneBytes`.
- Still different, because a valid character is one unit here and its bytes are apart in mlr: a separator that is one byte of a character
  does not split it, and two bytes that a program joins into a character are written alike but count as two until they are read again.
- An argument for another program that holds such a byte has U+FFFD in it, and half a surrogate pair on a Windows command line is one U+FFFD,
  where mlr has three: .NET takes and gives arguments as text.
- Speed did not change measurably: a UTF-8 CSV file of 36 MB through `cat` took 3.4 to 5.0 s before and 3.3 to 5.2 s after, in five runs each.
