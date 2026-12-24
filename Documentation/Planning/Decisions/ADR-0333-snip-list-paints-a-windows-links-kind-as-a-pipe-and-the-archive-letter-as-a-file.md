# ADR-0333 — snip list paints a Windows link's kind as a pipe and the archive letter as a file

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-590)

## Context

ADR-0082 recorded that in eza's Windows mode column the kind character takes its kind's style and `a` is uncoloured.
Its fixture held no link and left `fi` at its default, which is no colour. Measured again on the pinned eza 0.23.5
(Windows x64) with links to a file and a directory, a junction, and a broken one of each, giving every key its own colour:

- The `l` of all of them is painted `pi`, the key for a pipe: yellow by default. `ln`, in `LS_COLORS` or `EZA_COLORS`,
  colours the link's name and never the `l`.
- `a` is painted `fi`, on files, directories and links alike. It looks uncoloured only until `fi` is set.

## Decision

`PermissionsCell.WindowsSpans` paints as measured: `pi` for a link's kind and `fi` for `a`. This replaces those two points of
ADR-0082. The permissions column of Linux and macOS is unchanged: a link's `l` is `ln` there.

## Consequences

A colour scheme that sets `ln` alone leaves the `l` of a Windows link yellow, as eza does.
