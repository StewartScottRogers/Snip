# ADR-0415: At a terminal Snip shows control characters in names and field values as text, and leaves lines and programs' output alone

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-732, which took in BL-735, BL-797 and BL-895)

## Context

A terminal obeys what it is sent. Whoever chooses a file's name, or writes a file that is shown, can set the window's title, write the
clipboard, clear the screen or forge a line. ADR-0002 asks for the upstream's bytes, and the upstreams disagree:

| Command | What its upstream does at a terminal |
|---|---|
| `snip find` | fd writes C0, DEL, C1 and invisible characters in names as text; Snip too (ADR-0324) |
| `snip view` | bat writes C0, DEL and C1 in a file's name as text and passes its content through; Snip too (ADR-0319) |
| `snip list` | eza writes C0 and DEL in names as text; C1 in names, targets and headings, and everything in attribute names, goes through (ADR-0334) |
| `snip data` | mlr writes C0 but tab, LF and CR, and DEL, in names and values as text; C1, all of NIDX, comments and messages go through (BL-709) |
| `snip disk` | gdu's listing writes every name raw, also with `-c` (ADR-0294); its terminal UI leaves control characters out |
| `snip fuzzy --ansi` | fzf takes whole escape sequences out of a line; an ESC at its end or before a line feed, C1, and lone controls stay |

The fzf cases were measured again for this decision with the pinned 0.76.0. Some terminals obey C1 controls written as UTF-8, so U+009B is
as good as `ESC [` there.

## Decision

**A command differs from its upstream only at a terminal, and only for text that nobody means as a command to it.** Each stream is asked
about by itself. A pipe, a file, the .NET API and the MCP server always get the upstream's bytes, also with `--color=always`.

1. **Names are shown as text, in every command.** File names, paths, link targets, headings, extended attribute names, devices and mount
   points: C0 controls, DEL and C1 (U+0080 to U+009F). No name needs one, and fd, bat and eza already say so for most. A tab stays, except
   where the upstream writes it as text.
2. **Field names and values of `snip data` are shown as text, completely.** mlr promises this at a terminal and leaves holes in it. C1 is
   closed in every format, NIDX is treated as the other formats are, and so are comments passed by `--pass-comments`, which come from the
   same file. Tab, line feed and carriage return stay, as mlr chose: they are ordinary in data. `--pass-terminal-escapes` still turns all
   of it off.
3. **Messages on standard error** show the names, arguments and data they quote as text, when standard error is a terminal. Line feeds that
   belong to the message stay.
4. **Lines and content pass as the upstream sends them.** `snip fuzzy`, with and without `--ansi`, keeps all four cases of BL-895. Its
   output is the chosen line itself, as with `cat`, `snip view` and the lines `snip search` finds. Coloured lines are given to it on purpose,
   without `--ansi` it prints every sequence whole, and `--ansi` asks for colours to be read, not for protection. The
   list of its finder draws no control character. This also holds for names from its own walker: a line is treated alike wherever it came from.
5. **What the user's own program or arguments write passes too:** in `snip data`, `print`, `eprint`, `dump`, redirects of `tee`, `emit`,
   `print` and `dump`, and separators. A program may print colours on purpose, and mlr leaves these alone. `dump` can carry C1 and DEL from
   data; that is accepted.
6. **An export (`snip disk -o-`) stays gdu's JSON**, which escapes C0. It is meant for a program.

**Format and bidirectional characters stay as the upstream sends them.** They can make a name read wrongly, but not command the terminal or
start a line, and names in some languages, and joined emoji, need them. `snip find` escapes them because fd does.

**The text is the one the upstream writes elsewhere:** `\u{9b}` in `snip list`, painted `cc`; Go's `\x1b`, `\n` and `\u009b` in `snip disk`; `\u009b` for
C1 in `snip data`, valid in a JSON string, beside mlr's `^[`. `snip duplicates` uses `snip find`'s `\x1B`; `snip search` writes U+FFFD, as rg does (ADR-0452). A backslash is not doubled, so the
text cannot always be turned back into the name: use a pipe for that.

**Bytes that are not UTF-8.** Today `snip data` reads each as U+FFFD, so a raw 9B does no harm. Once BL-640 carries such bytes, a byte 80 to 9F
is written as `\x9b` at a terminal wherever C1 is shown as text, since a terminal that is not in UTF-8 obeys it. Every other such byte,
and all of them to a pipe or a file, stay as they are. The same goes for names of `snip disk` once BL-744 lands.

## Consequences

- Nothing changes with this decision itself. BL-940 (`snip disk`), BL-941 (`snip data`) and BL-942 (`snip list`) build it and hold the unit
  tests. For `snip fuzzy` the kept bytes are pinned in `FzfFilterAnsiEscapesTests`.
- Rule 1 also reaches `snip search` and `snip duplicates`, whose code writes names as they are: BL-943 and BL-944. rg turned out to replace them itself: ADR-0452 decides for `snip search`.
- This replaces what ADR-0294 and ADR-0334 say about names at a terminal, once those tasks land. The rest of both stands.
- `snip json` and `snip csv` write content (rule 4) and stay with their upstreams. Their messages were not looked at.
- Still open to a hostile file: a carriage return in a value of `snip data` can write over its own line, as in mlr.
- A differential test at a pseudo-terminal must expect these differences. Those through pipes are not affected.
