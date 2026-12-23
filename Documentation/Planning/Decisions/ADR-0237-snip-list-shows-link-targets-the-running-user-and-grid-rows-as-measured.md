# ADR-0237 — snip list shows link targets, the running user's cells and EZA_GRID_ROWS as measured

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-290, BL-347)

## Context

BL-097 left four parts of `snip list` approximate: icons beside a tree's branches or a FILE's parent, the user and group
cells of whoever runs it, link targets, and `EZA_GRID_ROWS`. eza is EUPL-1.2, so the rules below come only from running the
pinned eza 0.23.5: on Linux x86_64 in a container, as root, as an ordinary user and with mixed real and effective IDs
(`setpriv`), and on Windows x64.

## Decision

- **The name cell** is, in order: the tree's branches (`xx`), the icon in the name's style, the FILE's quoted parent
  (`lp`), the name; each follows the last by the shortest colour switch. With a hyperlink everything before the name is
  reset first and only the name is in the link. `EntryName` holds the branches, the parent and the link's target, so one
  place (`NameCell`) paints them.
- **A link's target** (ADR-0159) shows in the one-line, tree and long views, and in a grid whose width is not known. It never
  shows under `-X`, nor in a grid or grid-details of a known width: there a broken link's own name, and its icon, are `or`.
  A link whose text cannot be read has no arrow. The target's own last name picks its style, and a directory with
  a file system mounted on it is `mp`.
- **The resolved path** (hyperlinks, `--absolute=follow`) of a broken link is its own name in its resolved directory. Only
  a FILE given as a bare name, without a directory, resolves to nothing: it has no hyperlink and prints its name. This
  corrects ADR-0159, which had measured only that case.
- **The running user** is the real user ID, not the effective one, and `uu` wins over `uR`. Their groups are the ones the
  account database gives that user, not the groups the process runs with; a user without an account has none. .NET gives
  neither, so `SystemRunningUser` calls `getuid`, `getpwuid` and `getgrouplist` in the C library.
- **`EZA_GRID_ROWS`** is read when `-l` and `-G` are given without `--code`. When the grid has fewer lines of entries than
  it says, the header not counted, the long table is printed instead, with link targets, mounts and attributes. A value that
  is no number ends with exit code 3, after `COLUMNS` is checked and before `-T -aa` is refused; the message names the
  variable that was read, `EZA_GRID_ROWS` or `EXA_GRID_ROWS`.

## Consequences

- Reading a link's target costs one more system call for each link, whatever the view.
- On Windows .NET strips `\\?\` from a link to a device, so `\\?\NUL` prints as `NUL`; left as it is.
- macOS was not measured, because eza publishes no binary for it. It follows the Linux rules.
