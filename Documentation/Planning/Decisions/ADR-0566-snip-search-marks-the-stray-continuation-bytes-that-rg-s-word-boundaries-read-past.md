# ADR-0566: snip search marks the stray continuation bytes that rg's word boundaries read past

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-755)

## Context

rg searches bytes. Before a place, the regex crate goes back over at most four bytes to one that may start a character, and takes the
character that starts there, whatever follows it (`decode_last`). So in `a`, 0x80, `b` the byte before `b` is the `a`, and `\B` holds
there. A boundary that needs readable bytes (`\B`, `\b{start-half}`, `\b{end-half}`, so `-w`) is false where it can read no character.
snip's text is a .NET string, in which each broken byte was U+FFFF and every such boundary false beside it. Latin-1 files hold such
bytes (`°` is 0xB0). On 150 random files and patterns, 30 differed from rg 16.0.0.

## Decision

- `SearchedText.Decode` also makes a second string when a stray continuation byte has a character's first byte within reach
  (`StrayContinuationBytes`). Such a byte is U+FDD0 there behind a character of words and U+FDD1 behind any other. The regex cannot look at
  bytes, and with two marks a boundary only has to take U+FDD0 for a word character, with no look back of its own.
- Only a pattern that looks beside a place (`\b`, `\B`, a look-around) searches that string (`MarkedTextSearch`), with an expression of its
  own. The string is as long as the text, so places are the same in both. All other patterns and texts are searched as before.
- A line that starts with such bytes reads past them to the end of the line before. rg's printer sees that line end, and snip's puts it
  there. Whether rg's test of a line sees it depends on how its engine finds candidate lines, so snip tests a line by itself.
- A pattern that matches no text "anywhere", for the matches rg finds between the bytes of a character, must now do so between broken
  bytes too: `\b{end-half}` does not.

## Consequences

- One difference left: an empty half boundary, such as `\b{start-half}` alone, on a line of stray bytes after a line without a match.
- `-P` is unchanged: PCRE2 treats bytes that are not UTF-8 otherwise.
