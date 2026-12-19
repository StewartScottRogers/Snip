# ADR-0142 — gdu's scanner reads `lstat` from the C library on Linux and macOS

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-100)

## Context

ADR-0043 left `SystemScanFileSystem` approximating Linux and macOS: disk usage as the apparent
size rounded up to 4096 bytes, a directory's own disk usage as 4096 bytes, no hard links. gdu
6.0.0 takes all of these from `lstat`. Measured on 2026-12-18 with `gdu_linux_amd64` v6.0.0 on
ext4 (WSL Ubuntu, glibc 2.43), `-np -o -` on a tree with a 5000-byte file hard-linked into a
subdirectory, a 1,000,000-byte sparse file, a symbolic link and a directory holding 300 entries:

- A file's and a symbolic link's `dsize` is `st_blocks * 512` (16 blocks give 8192; the sparse
  file and the fast symbolic link 0).
- A directory's own disk usage is its `st_blocks * 512` (the 300-entry directory 12288); its own
  apparent size is 0 (BL-089 measured that too).
- A file whose `st_nlink` is above 1 carries its `ino` and `hlnkc`, is flagged `H`, and counts once.

The .NET runtime's own `SystemNative_LStat` (used by Snip.Walk, Snip.Duff) has no `st_blocks` or
`st_nlink`, and the BCL offers no other route, so the C library's `struct stat` is read directly.
Its layout differs by system and processor.

## Decision

- `Unix/LibcFileStatusReader` calls `lstat` into a 256-byte buffer, and `Unix/StatLayout` decodes
  `st_dev`, `st_ino`, `st_nlink`, `st_size` and `st_blocks` at each layout's offsets:
  Linux x86-64 (glibc's 144-byte layout), Linux Arm64, RISC-V 64 and LoongArch64 (the kernel's
  generic 128-byte layout) and macOS (the 64-bit inode layout, `lstat` on Apple silicon and
  `lstat$INODE64` on Intel). Any other system or processor (32-bit, s390x, ppc64le) keeps the
  ADR-0043 approximation.
- Linux loads `libc.so.6` and macOS `/usr/lib/libSystem.B.dylib` by name, not `libc`, whose
  mapping to the real C library is a JIT runtime convenience. On glibc older than 2.33, which
  exports no `lstat`, `__lxstat` (version 1 on x86-64, 0 on the generic layout) is used instead.
  The reader picks the first function that reads `/` with a non-zero inode; with none (musl, an
  unknown C library) the scan keeps the approximation.
- The calls are `DllImport` with byte-array parameters only (the path as null-terminated UTF-8),
  as Snip.Walk's and Snip.Eza's `lstat` calls are: no `unsafe` code, no string marshalling, and
  Native AOT generates each stub ahead of time with no trim or AOT warning. `LibraryImport` would
  need `AllowUnsafeBlocks` in the project for the same blittable call.
- `SystemScanFileSystem()` (this machine, as `snip disk` builds it) reads `lstat` off Windows;
  `SystemScanFileSystem(bool windows)` reads through `System.IO` alone, so tests that pin the
  approximation give the same answer on every system. The reader is a seam
  (`IUnixFileStatusReader`), and decoding and its use are unit tested on every system with
  hand-built buffers and a fake reader.

## Consequences

- On Linux and macOS `snip disk` reports gdu's disk usage and counts hard links as gdu does. Its
  `-np -o -` JSON export matched gdu 6.0.0's byte for byte on the fixture above (linux-x64,
  self-contained JIT build, run under WSL).
- The real call is excluded from coverage (measured on Windows), as other Unix-only readers are;
  `LibcFileStatusReaderTests` run it on Linux and macOS in CI. macOS and Arm64 layouts are proven
  only by CI and by the decoding tests, not by a run on this machine; Native AOT off Windows was
  not built here (a Native AOT build cannot cross-compile from Windows).
