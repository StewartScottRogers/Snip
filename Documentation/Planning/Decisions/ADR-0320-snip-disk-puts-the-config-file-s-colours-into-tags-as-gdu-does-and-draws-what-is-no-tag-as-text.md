# ADR-0320 — snip disk puts the config file's colours into tags as gdu does, and draws what is no tag as text

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-547)

## Context

gdu 6.0.0's config file has the sections `style:` and `sorting:`, which only the file can set. Its MIT source was read, and it was
driven with the same config files and keys as Snip in Windows pseudo-terminals, on temporary trees and on exports.

## Decision

As measured from gdu:

- **Two kinds of colour.** The header, the footer's fill, the selected row and marked rows look a colour up: a W3C name in lower case or
  `#rrggbb`, and anything else is the terminal's own colour. A row's numbers, a directory's name and the footer's text
  go into a tview style tag instead (`TaggedText`). A colour that makes the tag invalid is therefore seen in the listing as text,
  such as `[a b::b]`, and changes no style. One with more parts, such as `red:blue`, changes the background too.
- **No control character of a setting reaches the terminal.** `StyledText.Append` drops them, so of an escape sequence only
  its printable characters are seen, as in gdu.
- **`--no-color` does not switch everything off**: the header, the footer's fill and marked rows keep the colours of the file.
- **An empty colour is gdu's default**, not no colour.
- **`style.use-old-size-bar` and `--no-unicode` are the same switch**: either gives ASCII bars.
- **`sorting.by` is kept as text.** The footer names it as it is written, tags included. A name gdu does not know sorts by disk usage, with
  `-a` too. Only `asc` is ascending; any other order is descending. A key that sorts by the same name turns the order round, and
  any other starts ascending, so `s` after an unknown name gives `size asc`. `--reverse-sort` does nothing here.
- **The item count bar is drawn only beside the item count column.**
- **`style.progress-modal` changes nothing here.** gdu reads `current-item-path-max-len` and never uses it.
  `show-disk-progress-bar` acts only when a disk chosen in the `--show-disks` screen is scanned, which is not ported (BL-639).

## Known differences from gdu

- Only the first 10,000 characters of a setting are drawn, and as many columns of a bar, which an export's negative sizes can make endless. gdu draws all of
  it, which took it seconds for a colour of a million characters.
- An export whose sizes add up to nothing, though one is above nothing, ends gdu's listing. Snip shows `+Inf%` and a full row.
- A line feed in a sort name or footer colour ends gdu's footer there; Snip drops it as it does every control character.
- Of a tag's attributes only bold is drawn; underlining, blinking and links are not.
- The footer's count of marked items and the marked colour after the end of a row's text: BL-765.

## Consequences

`TuiTheme` holds the looked-up styles and the tags. New text in the listing or footer goes through `TaggedText`: `AppendTagged` for
a tag or a setting, `Append` for a name or anything typed, so that a file called `[red]` is still shown by its name.
