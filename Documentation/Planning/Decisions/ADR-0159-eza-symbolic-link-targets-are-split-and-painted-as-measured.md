# ADR-0159: eza's symbolic link targets are split and painted as measured

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-165)

## Context

eza's one-line and long views print a symbolic link as `link -> target`. eza is EUPL-1.2, so how the
target is split, quoted, coloured and marked comes only from running the pinned eza 0.23.5 binary,
on Windows x64 and on the Linux x86_64 release under WSL (where `ln -s` keeps the target text
exactly), with `--color=always` and `EZA_COLORS` overrides to name each key.

## Decision

- `Snip.Eza.Render.Names.Links.LinkNameCell` renders the cell from plain parameters: the link's
  `EntryName`, a `LinkTarget` (the stored text, the finally resolved kind, broken or not), the
  `NameSettings`, the link and target name styles, `LinkStyles` and a `LinkPathFlavour`. Reading the
  link and resolving the chain is the caller's.
- The link's own name is the `NameCell` without a `-F` mark; ` -> ` follows, the arrow in `xx`
  (`1;90`), or `or` (`31`) when broken.
- A resolving target is split into a directory and a last component by Rust-like path rules
  (`LinkTargetPath`): trailing separators and `.` are skipped (`sub/.` is `sub`), the directory is
  the stored text before the name with its own trailing separators and `.` trimmed
  (`sub//./s2///in.txt` prints `sub//./s2/`), a leading `./` is kept, and the platform separator
  follows the directory unless it is a lone root (`/home`, `\Windows`; but `C:\Windows` prints
  `C:\\Windows`). The directory is quoted on its own and painted in `lp`, separator included; the
  name is quoted on its own and follows by the shortest switch to the target's style
  (`ESC[36m/dev/ESC[1;33mnull`). `/` and `C:\` print their root separator alone. On Windows `\\?\`
  before a drive is dropped.
- A broken target (missing, or a loop) prints whole as stored, quoted as one, in `or` overlaid with
  `bO`: `bO`'s attributes added, its colours winning where it has them (`or=1;32:bO=4;35` gives
  `1;4;35`). It gets no `-F` mark; its link gets no hyperlink, and `--absolute=follow` prints the
  link's name. (Corrected by ADR-0237: that holds only for a FILE given as a bare name.)
- `-F` marks the target by its resolved kind after the reset (`ESC[1;34msubESC[0m/`); the link
  itself is never marked when its target is shown.
- Not measured, and left to the rules above: UNC targets (`\\server\share`, `\\?\UNC\`), and a
  forward slash inside a Windows target (Windows tools store backslashes).
- Seen while measuring and outside this decision: the grid view (no arrow) paints a broken link's
  own name in `or`, not `ln`.
