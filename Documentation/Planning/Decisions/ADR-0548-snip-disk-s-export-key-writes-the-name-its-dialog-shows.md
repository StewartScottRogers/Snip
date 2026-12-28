# ADR-0548: snip disk's export key writes the name its dialog shows

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-545)

## Context

gdu 6.0.0's `E` asks for a file name, starting at `export.json`, and writes the tree there with Go's `os.Create`. Measured in a
Windows pseudo-terminal, with its `internal/tui` (MIT):

- The dialog shows `export.json` every time it is opened, but gdu keeps the name typed into an earlier dialog, also one closed with
  Escape. Pressing `Export` without typing then writes that name: a user who typed the name of a file, thought better of it and
  later accepts `export.json` has that file overwritten.
- `os.Create` empties an existing file before it writes, so a full disk loses what the file held.

## Decision

1. **The dialog writes the name it shows.** Its screens are gdu's; only the file written differs, in the case above.
2. **The file is written into itself**, as with `os.Create` (a link is followed, permissions stay), but not emptied first: what
   needs more room is written first and cut off again when there is none, as ADR-0366 does for `-o`.
3. **The tree is turned into the export on the UI's thread**, which alone changes it, and the file is written beside the UI, under
   the box `Export in progress...`. As in gdu, `q` and `Q` still quit then; the other keys do nothing.
