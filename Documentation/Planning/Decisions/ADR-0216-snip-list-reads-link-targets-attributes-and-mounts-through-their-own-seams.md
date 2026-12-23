# ADR-0216 — snip list reads link targets, extended attributes and mounts through their own seams

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-289)

## Context

`--total-size`, `--mounts`, `--extended`, `--dereference`, `--smart-group` and `--short-nix` were measured on eza 0.23.5,
Linux x86_64 in a container and Windows x64. Three need facts .NET's `FileSystemInfo` does not give: a link target's
owners and mode, extended attributes, and the mount table. What eza does with them is not obvious from its help:

- `-X` takes a link's mode, owners, size, blocks and times from its target, but keeps the link's kind character, inode
  and link count, and still sorts by the link's own size. On Windows only the times change.
- A directory's `--total-size` counts what the filters hide, each hard link again, and other mounts; it is also what
  `--sort=size` sorts by. On Windows the option changes nothing.
- The long view reads attributes even without `-@`, for the `@` after the permissions.
- A directory with a file system mounted on it is painted `mp` in every coloured view, without `-M`.
- `--short-nix` abbreviates a hash after a `/` in any directory, never after a `\`.

## Decision

- **Three small interfaces beside `IEntryMetadataReader`** in Snip.Eza.Metadata: `ILinkTargetMetadataReader`,
  `IExtendedAttributeReader` and `IMountPointReader`. `EzaHost` holds one of each. `IEntryMetadataReader` stays a single
  `lstat`, which `--code` and the sorter also use.
- **`EzaEntryReader` applies `-X`, the totals and the attributes once, before sorting**, so sorting, the colour scale and the
  cells read one `EntryMetadata`. The totals replace `Length`; a target's length goes in `TargetLength`, because the two sort
  differently.
- **The C library is called directly** for attributes and macOS's mounts, as ADR-0014 does for link counts. Linux's mounts come
  from `/proc/self/mounts`.
- **macOS follows Linux.** eza publishes no macOS binary, so its answers there cannot be measured.

## Consequences

- A coloured listing reads the mount table once.
- `--total-size` reads the metadata of every entry below the directories listed, once each.
- An attribute that cannot be read hides all of its entry's attributes, as in eza.
