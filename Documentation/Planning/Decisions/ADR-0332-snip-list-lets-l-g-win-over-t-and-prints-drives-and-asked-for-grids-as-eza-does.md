# ADR-0332 — snip list lets -l -G win over -T, and prints drives and asked-for grids as eza does

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-588)

## Context

BL-289 found five differences between `snip list` and eza 0.23.5. eza is EUPL-1.2, so the rules below come only from running the
pinned binary: on Linux x86_64 in a container and on Windows x64.

## Decision

- **`-l -G` wins over `-T`**: directories are listed as without `-T`, as a grid of a known width and as the long table
  otherwise. Only the refusals of `-T` stay: with `-d` (exit code 2) and with `-aa` (exit code 3).
- **`-T` leaves out FILEs**: those `-I` matches, and with `-f` every directory, but not a link to one. Below a link that
  `--follow-symlinks` enters, `-f` leaves out nothing, whatever `-D`, `--show-symlinks` or `--no-symlinks` say. The `--loc`
  shares count only the FILEs that are drawn.
- **`-G` with no known width fits 80 columns.** Without `-G`, `-x` included, there is still one name per line. `-w 0` stands
  for no `-w`, except that `COLUMNS` is then not read, so even an invalid one is not refused.
- **A FILE's parent** loses its own trailing separators and `.` (`a/./b` is `a/b`). On Windows a drive or share stands apart from the
  path after it: its root is printed `\`, an entry of its root has both the root's separator and the joining one (`C:\\Windows`),
  `C:Windows` is `C:\Windows`, and `C:` is itself. The root of the current drive prints as `\`, and its entries as `\Windows`.
- **`--absolute=follow` through a link** already printed the directory's own path when measured again: resolving every link in
  the path, not only the last, had closed it. Tests now pin it through a link to a link and through loops, which end.

## Consequences

- A script that ran `snip list -G` into a pipe and read one name per line must use `-1`, as with eza.
- Left as they are, and filed as tasks: `-R -f`, the `.` entry of a link under `-aa`, the order of FILEs under `-l -G`,
  a header with no rows below it, and `--absolute` for a path ending in a separator or naming a share or a device.
- macOS was not measured, because eza publishes no binary for it. It follows the Linux rules.
