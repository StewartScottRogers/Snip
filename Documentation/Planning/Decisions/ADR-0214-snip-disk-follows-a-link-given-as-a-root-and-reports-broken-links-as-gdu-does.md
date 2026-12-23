# ADR-0214 — snip disk follows a link given as a root, and reports broken links as gdu does

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-343)

## Context

gdu looks at a root with Go's `os.Stat`, which follows a symbolic link, and under `-L` follows each listed link with
`followSymlink` (`pkg/analyze/symlink.go`, MIT, tag v6.0.0). Snip listed a root link by its own size and kept a broken
link under `-L`; on Linux a link that led back to itself ended the run with an unhandled exception.

Measured on 2026-12-22 with the pinned gdu 6.0.0 on Linux (a container) and Windows, 44 and 22 command lines:

- A root link to a file is listed by the file's size under the link's name; one to a directory is scanned, its paths
  starting with the link's. A broken one is refused, exit 1: `stat <link>: no such file or directory` on Linux,
  `CreateFile <link>: The system cannot find the file specified.` on Windows, and other reasons for a missing
  directory, a file in the way and a loop.
- Under `-L` a broken link is left out, its directory gets the flag `!`, and stderr says
  `gdu: cannot access '<link>': No such file or directory`. These lines and those for unreadable directories come in path order.
- A broken link whose text names something in the *working* directory counts as that: gdu reads the text again from there.
- `--type` and `--exclude-type` leave a link out before it is followed, so no line is printed for it.

## Decision

- `ScanRoots` follows a root link and keeps the link's path; `BrokenLink` finds the reason a link cannot be followed.
- `DirectoryScan` collects the stderr lines as it meets them, and gives them in path order.
- The working-directory lookup is copied, since the tool matches gdu's output.
- `IScanFilter.MayIncludeByName` asks the filters that need only a name before a link is followed.
- A junction or mounted volume given as the root is followed too, though a listed one is a file (ADR-0219). .NET leaves the
  `\\?\` out of a mounted volume's target, so `MountPoints.LinkTextOf` puts it back.
- `FinalLinkTargetPath` resolves links name by name. .NET's `ResolveLinkTarget` throws on a loop, and off Windows drops
  `..` from the text before it follows the directories in front, so a link seen through a linked root would lead elsewhere.

## Consequences

In the terminal UI a linked root is browsed as a directory, so the delete and empty keys act in the directory it leads to.
gdu.exe does the same, measured in a pseudo-terminal on temporary trees with a junction and with a symbolic link as the root:
the selected item goes from the target directory, the root link stays, a link or junction inside is deleted itself and not
gone through, and emptying a link is refused (measured on a symbolic link; `LinkedRootDeletionTests` covers a junction).
ADR-0204's rules give this unchanged: a root cannot be deleted, only emptied, and no link between the root and the item
is followed. `LinkedRootDeletionTests` holds the code to it on real links and junctions.
A root link that is pointed elsewhere after the scan is followed to its new place, as gdu's source reads; that was not measured.
A scan still gives an unreadable directory 0 bytes and Go's whole error text, where gdu gives 512 bytes and the reason
alone; that predates this decision and has its own task.
