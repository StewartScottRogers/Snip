# ADR-0318 — snip disk's filters follow gdu's, and take the marks away at once

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-543)

## Context

`/` and `T` open an input line at the left of gdu's footer and filter the listing as the user types. The pinned gdu 6.0.0
(`gdu.exe`, Windows x64) and `snip disk` were run with the same keys on the same trees in a Windows pseudo-terminal on
2026-12-23, and gdu's `internal/tui` at v6.0.0 and tview v0.42.0 (both MIT) were read. In gdu:

- The name filter is plain text found anywhere in the name shown, in any letter case. Nothing in it is a pattern, so none is
  invalid or slow. Over several roots the name shown is the whole path.
- The type filter is a list of extensions with commas. It is compared with what follows a file's last dot, in any letter case,
  and leaves every directory. `gz` finds `a.tar.gz` and `cfg` finds `.cfg`; `tar.gz` finds nothing.
- Enter and Tab give the keys back to the listing and keep the filter. Escape closes the line; in the listing it does nothing.
- Entering or leaving a directory closes both filters. Sorting, changing columns and `r` keep them.
- The totals count what is shown, but the bars stay parts of all items.
- Ignored rows are known by their index alone. A filter moves the rows, so another item may be shown as ignored.
- Opening a line that was closed unmarks everything, but the check marks stay on the screen until something draws the listing
  again.
- Pasted text is typed text: gdu does not ask for bracketed paste. A line end in it is Enter, and what follows are keys of the
  listing, `d` too.

## Decision

- Snip does the same with the keys its decoder knows (BL-776 has the rest: Ctrl+J and characters past U+FFFF), with two exceptions that keep the screen true and the UI alive:
  - Opening a filter takes the check marks off the screen at once, because the items are no longer marked.
  - A bar is at most 10,000 blocks. With an ignored row and a filter an item can be many times the whole its bar is a part of, or
    a part of nothing. By its source gdu would then draw a bar without a sensible end; that was read, not measured.
- The filters belong to `DirectoryBrowser` (`ListingFilters`), which closes them when it lists another directory. Their rows
  are the only rows, so no key can act on an item that is hidden. The input lines are a page (`FilterInputLines`).

## Consequences

- Text pasted with a line end in it can press the listing's keys, as in gdu. Deleting still asks first unless the user chose
  not to be asked.
- Marks made while a filter is in force last until its text changes or its line closes, and `d` and `e` act on them. An item that a
  new text hides is never marked.
- `TextField` also moves with Up, Page Up and Page Down, as tview's does.
