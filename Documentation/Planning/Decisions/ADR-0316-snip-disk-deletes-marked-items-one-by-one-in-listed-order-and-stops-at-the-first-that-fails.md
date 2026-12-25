# ADR-0316 — snip disk deletes marked items one by one in listed order, and stops at the first that fails

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-539)

## Context

In gdu 6.0.0's terminal UI space marks items, `d` and `e` act on all marked ones, and `p` prints their paths after quitting.
Its MIT source was read, and it was driven with the same keys as Snip in a Windows pseudo-terminal on temporary trees.

## Decision

As measured from gdu:

- **A mark belongs to the listed directory.** Entering or leaving a directory and sorting unmark everything; the columns and
  ignoring do not. So a directory and something inside it are never marked together. (Several roots are not a way
  round this: gdu and Snip refuse a root that lies in another.)
- **Only marked items that are listed are acted on**, in the order of the rows, wherever the cursor is, on the `/..` row too.
- **One refused item refuses all.** Every item is checked before the question. A scanned root, or off Windows a name that is
  not UTF-8 (ADR-0297), keeps the others from being touched as well.
- **The items are looked at again one by one as each is deleted** (ADR-0204), so one that is gone counts as deleted, and one that
  became a link goes as a link or, for `e`, is refused.
- **The first failure stops the rest.** Those deleted before it leave the listing, the totals and the marks. The one that
  failed and those never reached stay listed and marked, and the first row is selected. When the first one fails,
  nothing changes.
- **The footer counts the marks first**, in the bar's own colours with `--no-color` too, and the blue of a marked row goes on to one column past
  the longest row (BL-765). An ignored row has no blue, and the selected row's colour covers it.
- `p` keeps the paths and unmarks the items; pressing it again adds more, also the same path twice. Marks alone print nothing.
- **`SideEffectGate` is asked before every single entry** is deleted or truncated, not once for the action (ADR-0213). A refusal is an
  ordinary failure, so it is shown, and stops the rest.

## Known differences from gdu

- With `--ctrl-c-quits`, gdu prints the paths before it leaves its own screen, so at a terminal they vanish with it. Snip prints
  them afterwards, as for q. The bytes are the same when standard output is a file.
- `D` acts on marked items once it is ported (BL-537).
- A rescan (`r`, ADR-0315) unmarks everything. gdu keeps its marks on the items of the old listing: its footer still counts them, no
  row shows them, and `d` then does nothing at all (measured). Snip leaves no mark on an item that is no longer listed.

## Consequences

`MarkedItemSelection.MarkedOrSelectedItems` is what a key that changes the disk acts on; the trash key uses it too. The name and
type filters must clear `MarkedItems` whenever their text changes, as gdu does (measured for the name filter).
