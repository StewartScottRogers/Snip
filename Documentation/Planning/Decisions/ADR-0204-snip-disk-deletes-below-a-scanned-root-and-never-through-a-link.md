# ADR-0204 — snip disk deletes only below a scanned root, and never through a link

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-536)

## Context

gdu's `d` and `e` keys delete and empty the selected item. gdu 6.0.0 makes every such change through Go's `os.Root`,
which cannot leave the scanned root even when a directory is swapped for a link meanwhile. .NET has nothing like it.
`File.Delete` and `Directory.Delete` differ in more ways: on Windows they refuse a read-only file, which gdu deletes,
and take the name `notes.` for `notes`, another file.

The pinned `gdu.exe` was measured on 2026-12-22 in a Windows pseudo-terminal, on temporary trees; its
`internal/tui` and `internal/remove` at v6.0.0 (MIT) give the rest.

## Decision

- **Where an item is comes from the tree's names**, not from a path: the scanned root and the names below it, each
  checked to be a single name (`DeletionTarget`). A scanned root itself is refused, though a root directory may be emptied.
- **No link is followed.** Before a change, every directory between the root and the item is looked at, and a link there
  stops it. A link that is the item, or lies in it, is deleted itself. On Windows a mounted volume counts as a link, and
  a cloud file's reparse point does not.
- **On Windows it deletes as Go does**: a POSIX delete on the entry's handle that ignores the read-only attribute
  without clearing it, since other hard links share it, on `\\?\` paths.
- **The disk is worked on beside the UI, the tree changes on the UI's thread** (ADR-0197), from what the work reports as done.
- `delete-in-parallel` deletes a directory's subdirectories at once, and leaves the rest when one of them stays, as gdu does.

## Known differences from gdu

- gdu resists a directory swapped for a link while it deletes; Snip looks just before it deletes, so a swap in that
  moment is not seen.
- Off Windows, a directory that became a link to a place inside the same root is refused too; gdu follows it.
- When emptying a directory stops halfway, the listing's totals are right at once; gdu's are old until the next key that
  lists again.
- After the question about quitting is closed, gdu draws the "Deleting" box with a thin border and lets keys through to
  the listing. Snip keeps both as they were.
- `delete-in-background: true` deletes as without it, with the box, until its own task (BL-573) is done.
- Off Windows, emptying a named pipe waits for a reader; gdu refuses it.

## Consequences

The trash key (BL-537) uses the same checks, question and state, and the marking keys (BL-539) give the same code
several items.
