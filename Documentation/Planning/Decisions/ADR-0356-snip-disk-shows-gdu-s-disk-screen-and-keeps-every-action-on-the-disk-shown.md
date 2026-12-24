# ADR-0356 — snip disk shows gdu's disk screen and keeps every action on the disk shown

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-639)

## Context

`gdu -d` at a terminal shows the mounted disks as a screen. A key scans one, and in that scan `d` and `e` delete. Measured on Linux in a
pseudo-terminal with the pinned gdu 6.0.0 and tmpfs mounts with made-up names, with its source (MIT) for what no measurement can show:

- Enter, right and `l` scan the selected disk's mount point, sorted as at the start. What is mounted below it is left out, listed or not,
  except a directory of the same file system bound to another place. gdu tells them apart by the mount table's device numbers.
- In that scan Enter does nothing: the table still has the disks' answer to it. Right and `l` open a directory.
- Left or `h` at the top of the scan reads the disks again and shows them. The path of the scan stays above them, and `Q` prints it.
- Only `s` and `n` sort the disks. The other sort keys count for what the next `s` or `n` does.
- Marks and ignored rows stay when the disk is left: the next disk's footer said `Selected items: 1`, and its rows with the ignored
  numbers were ignored. The filters stay too, with their line on the screen.
- gdu reads the disks on the thread that answers the keys, so by its source a mount that does not answer leaves it without keys.

## Decision

- **The screen, its keys and its order are gdu's**, the dead Enter key and tags in a device's or mount point's name included.
- **Leaving a scan drops it, with its marks and ignored rows.** While the disks are shown there is no tree and no selected item, so every
  action that takes one has nothing to act on, and a disk is no item that could be deleted or emptied.
- **What a disk leaves out is found when it is first scanned, and holds for every scan until another is chosen**, `r` included. The mount
  table is read for it, and only the chosen disk is asked for its device number.
- **The disks are read again beside the UI.** Meanwhile `q`, `Q` and Ctrl+C work and no other key does anything. The first reading is
  before the UI takes the terminal, so Ctrl+C ends it.
- **When they cannot be read again**, gdu's error is shown over what was there, and the keys go on working.
- **The selected disk is always scrolled into view.** gdu can leave it out of sight after a page key and a smaller window.
- **The scan's progress bar** and the terminal's own progress indicator (`ESC ] 9 ; 4`) on standard error are gdu's.

## Consequences

- With `--db` the database holds the scan of the disk chosen last, as gdu's.
- **macOS is unmeasured**, as in ADR-0235. By gdu's source, when `/System/Volumes/Data` is chosen, other mounts are looked for below it too.
- A silent mount was not measured: it needs more rights than mounting tmpfs. Tests with fakes cover it.
