# ADR-0197 — gdu's tree changes in place and finds hard links by walking it

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-535)

## Context

gdu's delete, empty and rescan keys change the scanned tree without scanning all of it again. gdu 6.0.0
(`gdu.exe`, Windows x64) was measured on 2026-12-22 in a pseudo-terminal, by exporting the tree (`E`) after each change;
hard links were measured on a tree read from an export with inodes (`-f`), because gdu knows none on Windows. gdu's
`pkg/analyze`, `internal/session` and `internal/remove` at v6.0.0 (MIT) give the rest.

- A delete subtracts the item from every directory above. Their modification times stay, even when the newest file
  went, and so do their flags. A directory left with nothing in it has 0 bytes, not the 512 a scan gives it.
- An emptied file stays as an item of 0 bytes with its name and flag, and no modification time or inode.
- A deleted or emptied hard link that was not counted takes no size with it. When the counted one goes, the next link
  in the tree is counted instead, in its own directory and those above it.
- A rescan puts the new scan where the old one was and adds the whole tree up again, starting from the times and flags
  the directories have: a directory above never gets an earlier time, and stays flagged `.`.

## Decision

- `DiskDirectory` has `Remove`, `ReplaceWithEmptyFile` and `ReplaceWithNewScan`, which do the above; `DiskItem` has its
  `Parent`. The caller changes the disk first and calls them from one thread.
- gdu keeps an index of every hard link beside the tree. Snip has none: `ItemRemovalTotals` walks the tree for the other
  links, in the order the totals count them, and only when the removed item holds a hard link. The answer is the same,
  and nothing has to be kept in step with the tree.
- A directory an export kept whole is marked on itself (`DiskDirectory.KeepsTotals`) instead of in a set the JSON reader
  drops, so that adding the tree up again after a rescan leaves its totals alone, as gdu's `statsFromJSON` does.

## Consequences

- The delete, empty and rescan keys (BL-536, BL-538) only change the disk or scan, and call one method.
- Removing many hard-linked items one by one walks the tree once for each.
