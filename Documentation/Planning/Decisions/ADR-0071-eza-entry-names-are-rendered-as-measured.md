# ADR-0071: eza's entry names (icons, classify, quoting, hyperlinks, absolute paths) are rendered as measured

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-122)

## Context

`--icons`, `EZA_ICON_SPACING`, `-F`/`--classify`, quoting and `--no-quotes`, `--hyperlink` and
`--absolute` all shape one entry's name cell. eza is EUPL-1.2, so the rules and the icon table come
only from its documentation and from running the pinned eza 0.23.5 binary (Windows x64) on fixtures.

## Decision

- `Snip.Eza.Render.Names` takes resolved settings as plain parameters (`NameSettings`, `EntryName`,
  the name's `AnsiStyle`), with no reference to `Snip.Eza.Options`, and returns a `GridCell`.
- The icon table is measured: one file per extension (about 480) and per well-known name (about
  250), one directory per well-known name (about 80), listed with `eza -1a --icons=always`; only
  entries that differ from the fallback are kept (`Names/Icons/IconsBy*.cs`). Lookup order is the
  measured one: a directory by exact name, else U+F115 when empty and U+E5FF when not; anything
  else by exact name, then by extension in any letter case, then U+F15B with a dot and U+F086F
  without. A name the measurement did not cover gets the fallback; widening the table is new
  measurement, never a copy of eza's source.
- The icon colour is the name style's background turned into a foreground when it has one, else
  its foreground, with no attribute (measured with `EZA_COLORS=di=1;34;41`). With a hyperlink the
  icon style is reset before the link opens; without one the name follows by the shortest switch.
- Quoting: a name with `'` is double-quoted, else a name with a space single-quoted; nothing else
  quotes (measured over `!$&()+,;=@[^\`{~#%`). Names with `"`, tabs or control characters cannot be
  made on Windows and are left to a later measurement on Linux.
- `-F` marks a directory `/` and a link shown without its target `@`. Windows eza marks no file
  executable and cannot make pipes or sockets, so `*`, `|` and `=` follow the `ls -F` convention
  eza's manual names; a differential test on Linux will confirm them.
- Hyperlinks are OSC 8 to `file://` plus the resolved path, `\\?\` dropped, with spaces and
  non-ASCII bytes percent-encoded and nothing else. On Linux this gives `file:///path`; whether eza
  adds a host name there is unmeasured.
- `EZA_ICON_SPACING` is an unsigned 32-bit number (optional `+`); the three Rust parse errors exit 3
  with eza's message. eza reads it only when `--icons` is `always` or `auto`; the caller decides that.
- Display width counts an icon as one column, East Asian wide characters as two and combining marks
  as none.

## Consequences

The composer (BL-124) resolves WHEN values with `DisplayWhenChoice`, supplies absolute and resolved
paths, and prints a symbolic link's `->` target itself; the link target rendering is its own task.
