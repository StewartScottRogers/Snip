# ADR-0324 — snip find colours links, modes and special files as the lscolors crate does

- **Status:** Accepted; amends ADR-0020
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-583)

## Context

ADR-0020 read only `di`, `fi`, `ex` and suffixes from `LS_COLORS`, so a link was coloured as a plain file, and it was measured on
Windows only. fd 10.5.2 chooses colours with the `lscolors` 0.21.0 crate (MIT OR Apache-2.0, recorded in
`Documentation/Product/Upstreams/Fd.md`). The crate was read and its rules measured on fd 10.5.2 for Linux (as an ordinary user) and Windows.

## Decision

`FdColourTable` follows the crate's rules:

- **Links.** An unfollowed link takes `ln`. When `or` has a style and the link leads nowhere (missing target, a loop, or a directory on
  the way that may not be entered), it takes `or`. `mi` never colours a link. `ln=target` is an invalid style, so it removes `ln`; fd does
  not colour a link as its target. With `-L` a followed link is coloured as its target; a loop is then an error, not a result.
- **Modes.** A file takes the first of `su`, `sg`, `ex`, `mh` that has a style and applies, before any suffix; a directory the first of
  `tw`, `ow`, `st`. Pipes, sockets and devices take `pi`, `so`, `bd`, `cd` and never a suffix. `ca` and `do` colour nothing.
- **No style.** A style of nothing, `0`, `00` or one with an invalid code removes its key, and the entry falls back to `no`, except that a
  file does not once `fi` was removed. A style that sets nothing (`39`) is a style: the entry is plain. A suffix without a style leaves `fi`.
- **Built-in entries** hold for every key `LS_COLORS`, or fd's own table, does not give. fd's own table starts with a newline, so its first
  key is not `ow`, and `ow` keeps the built-in `34;42`.
- **Styles.** `0` resets the attributes only, not the colours (ADR-0020 said both); 22 to 29 remove attributes; an incomplete 38, 48 or 58
  ends the style and keeps what came before; 58 is read and not printed; one leading `+` is accepted.
- **Entries.** Text after a second `=` is dropped. Suffixes ignore the case of ASCII letters only, and compare exactly only when the
  same suffix in another case has another style.
- **Escape sequences in `LS_COLORS`** are never printed: a style is numbers or nothing, and only its numbers are written.

At a terminal fd writes control and invisible characters in results as text (`\x1B`, `\u{202E}`), coloured or not; `FdResultFormatter`
does so too. `NO_COLOR` set to an empty value does not turn colour off in fd, so `FdSearch` treats it as not set.

The table asks an `IFdColouredEntry`, whose members read the disk only when called. Nothing is asked without colour. With colour, a file or
special file costs one `stat` on Linux and macOS and a link one attempt to follow it; a coloured search no longer opens each directory to see
whether it is empty. Hard links are counted (`statx`, or macOS `stat`) only when `mh` has a style.

## Consequences

- .NET reads a name that is not UTF-8 with U+FFFD in it and cannot find the file again. Such a file is plain, as in fd, but fd colours
  such a link or executable and Snip does not.
- Two spellings of a suffix whose styles print alike but are not the same to the crate (`5` and `6`, or a differing underline colour) count
  as one style here.
