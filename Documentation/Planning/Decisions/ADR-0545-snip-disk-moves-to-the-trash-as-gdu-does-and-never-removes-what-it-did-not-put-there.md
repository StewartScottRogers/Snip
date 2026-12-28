# ADR-0545 — snip disk moves to the trash as gdu does, and never removes what it did not put there

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-537)

## Context

gdu 6.0.0's `D` key moves items to the trash: through `--trash-command` when it is given, else into the FreeDesktop
trash (Linux and other Unixes), through `/usr/bin/trash` (macOS), and on Windows not at all. Its `internal/remove` at
v6.0.0 (MIT) was read, and the pinned Linux binary was driven in a pseudo-terminal in a container, on temporary trees.

## Decision

- **As gdu, per system.** On Windows `D` asks and then says `move to trash is not supported on Windows`, or
  `trash command is not supported on Windows`. There is no Recycle Bin. On macOS `/usr/bin/trash` is run. Elsewhere
  Snip writes the FreeDesktop trash itself, in `$XDG_DATA_HOME/Trash`, else `~/.local/share/Trash`.
- **The command is read by `/bin/sh`, the path is not.** The path is `$1` and `GDU_TRASH_PATH`, and `"$@"` is appended
  to a command that does not name `$1`, `$@`, `$*` or `${1}`. `$0` is `gdu`, so the shell's messages read the same.
- **The same checks, question and state as `d`** (ADR-0204, ADR-0316). No link between the scanned root and the item is
  followed, on Windows too, both before the question and just before the move. A link that is the item moves itself.
- **To another file system** the item is copied, links as links, and removed only once the whole copy is there. A
  named pipe, socket or device stops the copy, which is then removed.
- **A refusal changes nothing.** `SideEffectGate` is asked before each change and each program (ADR-0213).

## Known differences from gdu

- When the name in `files/` is taken at the moment of a move to another file system, gdu removes what took it when the
  copy fails over it. Snip leaves it and takes the next name.
- gdu copies a directory into itself when it holds the trash and the trash is on another file system, until the disk is
  full. Snip says `invalid argument`.
- A `--trash-command` whose shell is ended by a signal is `exit status 137` or the like, where gdu says `signal: killed`.
- An item below a directory that became a link to a place inside the same root is refused; gdu follows it.
- An item whose path is not valid UTF-8 is refused, as for `d` (ADR-0297).
