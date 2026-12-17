# ADR-0062: eza's entry metadata is read through FileSystemInfo on Windows and lstat on Linux and macOS

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-119)

## Context

`Snip.Eza.Metadata` formats `EntryMetadata` as pure functions (ADR-0045) and left reading the file system
out. eza is EUPL-1.2, so what it shows per platform comes from the pinned eza 0.23.5 Windows binary's
behaviour, never its source. The base class library gives kind, length, times and attributes everywhere and
`UnixFileMode` off Windows, but no link count, inode, block count or owners.

## Decision

- **One seam.** `IEntryMetadataReader.Read(path)` reads one entry without following a final symbolic link;
  `SystemEntryMetadataReader` is the real one, picking the platform once. Render and the command take a fake.
- **Windows reads `FileSystemInfo`.** Kind is `Symlink` when the entry has a link target, else `Directory` or
  `File`; length is a file's length and 0 for a directory; attributes are `File.GetAttributes`. Measured:
  eza 0.23.5 on Windows shows the last write time for `--changed` (a file whose write time was set to 2020
  shows 2020 under `--changed`, not the moment its metadata changed), so `Changed` is the last write time.
  It ignores `-H`, `-i` and `-S`, so the Unix fields stay null.
- **Linux and macOS read `lstat`.** Mode, owners, size, the four times, inode and device number come from
  the .NET runtime's own `SystemNative_LStat` shim, whose layout is the same everywhere (ADR-0014). The birth
  time is null when the shim's flag says the file system did not record it. The shim keeps no link count or
  block count, so those come from the C library's `lstat` with `struct stat` offsets for Linux on x64 and
  Arm64 and for macOS (`lstat$INODE64` on Intel); on any other processor they stay null rather than guessed.
  Allocated bytes are `st_blocks` times 512. Owners' names come from `getpwuid` and `getgrgid`; an ID with no
  name gives a null name. A device's `st_rdev` is split by glibc's `major`/`minor` on Linux and by macOS's
  macros on macOS.
- **What runs only off Windows is excluded from coverage** (coverage is measured on Windows), as in Snip.Walk
  and Snip.Duff; turning the raw numbers into `EntryMetadata` (`UnixEntryMetadataBuilder`) is a pure function
  covered everywhere.

## Consequences

The Unix tests in `SystemEntryMetadataReaderTests` run only on Linux and macOS CI. A new processor needs its
`struct stat` offsets added before `-H` and `-S` show numbers there.
