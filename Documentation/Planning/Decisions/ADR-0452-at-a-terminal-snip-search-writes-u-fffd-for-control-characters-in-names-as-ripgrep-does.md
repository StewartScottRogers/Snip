# ADR-0452: At a terminal snip search writes U+FFFD for control characters in names, as ripgrep does

- Status: Accepted
- Date: 2026-12-25
- Decided by Claude under Stewart's delegation (BL-943)

## Context

ADR-0415 says that `snip search` shows control characters in names at a terminal as `snip find` does (`\x1B`). It took for granted that rg
sends them raw. Nobody had measured it, and it is not so. rg 16.0.0 on Linux, at a pseudo-terminal, in headings, before lines, with `-l`,
`-c` and `--files`:

| In a path | rg writes |
|---|---|
| C0 (U+0001 to U+001F, a tab included), DEL, C1 (U+0080 to U+009F) | one U+FFFD for each |
| a byte 80 to 9F that is not UTF-8 | one U+FFFD |
| any other byte that is not UTF-8, and a character cut short | the byte |
| format and bidirectional characters, U+00A0, U+2028, private use | the character |

| Where | rg writes |
|---|---|
| standard output is a pipe or a file, also with `--color=always` | the path's bytes |
| `--path-separator` with a control character | U+FFFD for it: the separator is put in first |
| `--json`, the matched lines, `-r` and the separators | as they are |
| the address of a hyperlink, at a terminal or not | `%XX` for C0, DEL, C1 and each byte that is not UTF-8 |
| a path that starts a message, standard error a terminal | U+FFFD |
| the second path of `PATH: IO error for operation on PATH`, the path of `-f`, arguments, logs, the standard error of `--pre` | as it is |
| any message, standard error not a terminal | as it is |

Each stream decides for itself: whether the other one is a terminal changes nothing.

## Decision

This replaces what ADR-0415 says of `snip search`, and nothing else in it. `snip find`, `snip disk` and `snip duplicates` keep their form.

1. **Standard output is rg's, byte for byte**, at a terminal too (ADR-0002). `--stats` counts the bytes written, as rg does.
2. **In messages, U+FFFD takes the place of every control character that is not rg's own**, whenever standard error is a terminal: in every
   path, argument and log, and in what a `--pre` program wrote. There snip differs from rg on purpose. A line feed in a path would forge a
   message. In the lines that a refused pattern and a `--pre` program give, line feeds and tabs stay.
3. **A hyperlink's address percent-encodes what rg's does.** snip sent C1 controls in it raw.

## Consequences

- U+FFFD does not say which character it stands for. Use a pipe or `--json` for that.
- On Linux and macOS .NET gives a name's byte that is not UTF-8 as U+FFFD already, so snip writes U+FFFD for the bytes that rg passes too.
- A Windows console whose code page lacks U+FFFD shows `?` (ADR-0141).
- `RipgrepTerminalDifferentialTests` compares both programs at a Linux pseudo-terminal, `RipgrepWindowsConsoleNamesTests` on Windows.
