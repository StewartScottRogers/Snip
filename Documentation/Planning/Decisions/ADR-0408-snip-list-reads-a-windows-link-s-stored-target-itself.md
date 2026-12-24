# ADR-0408 — snip list reads a Windows link's stored target itself, and follows it as a path

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-562)

## Context

`snip list` read links through .NET's `LinkTarget`, `ResolveLinkTarget` and `Directory.Exists`. Measured beside the pinned eza
0.23.5 on Windows x64, with junctions made to hold each kind of target:

- `Directory.Exists` is true for a junction, or a symbolic link to a directory, whose target is gone. So such a link named as
  a FILE was opened as a directory: `The system cannot find the path specified. (os error 3)`, where eza lists the link.
- `LinkTarget` cuts four characters off every target of a junction, so a mounted volume lost its `\\?\`, `..\t1` was shown as `1`,
  and a target of fewer than four characters ended the program with an exception.
- eza prints `\??\` as `\\?\`, and drops that before a drive, or with `UNC` before a share, only when the path has fewer than
  260 characters with it and Windows would leave the rest as it is. It stays before `C:\a\..\b`, `C:\a.` and `Volume{...}\`.
  Symbolic links follow the same rule. A target stored without `\??\` is printed as stored.
- What a target leads to is found by following the printed text as a path, from the link's directory: a junction to a file, or with a
  relative target, is shown as leading somewhere, though Windows itself does not follow it.

## Decision

- `WindowsLink` in `Snip.Eza.Metadata` reads the reparse data with `DeviceIoControl` and applies these rules to symbolic links,
  junctions and mounted volumes alike. It is a system call, not a package (as in ADR-0219).
- `Snip.Eza.Render` prints the target it is given, and no longer drops a prefix.
- Whether a link leads to a directory is asked of `SystemLinkTargetMetadataReader.LeadsToDirectory`, never of `Directory.Exists` alone.

## Consequences

The git columns follow links by the same text (`EzaRealPaths`, ADR-0326), without `\\?\` before a drive. `--absolute=follow` still differs for a
junction that Windows itself does not follow, as `KnownDifferences.txt` says.
