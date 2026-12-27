# ADR-0493: snip list makes a Windows path absolute from its text, as eza does

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation

## Context

`snip list --absolute` built its paths with `Path.GetFullPath`, which the pinned eza 0.23.5 does not agree with (measured
for BL-927, never from its source). `GetFullPath` drops the dots and spaces at a name's end, expands 8.3 short names, makes
a drive-relative path such as `C:` absolute and turns `/` into `\` inside a server and share. It also put `\\?\` before a
path that already began with `\\`, which named nothing Windows can open. Below a drive alone, `Path.Join("C:", "src")` is
`C:\src`, so `snip list -R C:` and `-T C:` went into the directories at the drive's root.

## Decision

- `--absolute=on` works on the text alone (`EzaWindowsPath.Absolute`). A drive, or a server and share, stays as typed; every
  separator after it is one `\`; `.` goes and `..` takes the name before it; names are otherwise kept. A path relative to a
  drive stays relative. A path with no drive or share takes the working directory's.
- `--absolute=follow` and `--hyperlink` put the resolved path behind `\\?\`, a share behind `\\?\UNC\`, turn `\\.\` into
  `\\?\`, write the drive letter as a capital and end only a drive with a separator (`EzaWindowsPath.Verbatim`).
- An entry below a drive alone is joined to it without a separator (`EzaChildPath`).

Paths off Windows are not changed.

## Consequences

The paths above match eza byte for byte (`EzaAbsolutePathDifferentialTests`). Under `--absolute=follow` eza also writes each
name in the case the disk has, and snip keeps the case typed: both name the same file, and it is noted in
`KnownDifferences.txt`.
