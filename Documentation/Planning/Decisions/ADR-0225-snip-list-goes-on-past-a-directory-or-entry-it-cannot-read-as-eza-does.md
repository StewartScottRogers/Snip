# ADR-0225 — snip list goes on past a directory or entry it cannot read, as eza does

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-589)

## Context

A directory the user may not read ended `snip list` in an unhandled exception. eza 0.23.5 was measured on Linux x86_64 (an
ordinary user in a container; other errors injected with strace) and on Windows x64 (access denied on temporary
directories; directories deleted while eza listed them). In every case below eza exits 0.

- **Without `-T`, on standard error, the same on both systems.** Where a denied directory's listing would stand:
  `Permission denied: PATH - code: 13`, unquoted, 13 on Windows too and for `EPERM`. Then, once the directories listed beside
  it are done, an empty line, `Skipped N directories due to permission denied: ` with a space at its end (never "directory"),
  and each path after two spaces. The FILE arguments share one block; under `-R` the directories below each directory have
  their own, written when that level ends. Standard output has no heading for the directory.
- **Any other error without `-T`** is one line on standard error, `PATH: MESSAGE (os error N)`, and joins no block.
- **With `-T`, on standard output**, the directory has one child, `<MESSAGE (os error N)>`, painted `or`, after its extended
  attributes: `Permission denied (os error 13)` on Linux, `Access is denied. (os error 5)` on Windows.
- **An entry that itself cannot be read** (its directory may be read but not searched, or it was deleted since) is still
  listed. On Linux it has no permissions, 0 links, inode 0, size 0, root for its owner and no dates; its kind is what the
  directory records. On Windows a file has size 0 and no date.
- `--git` takes an unreadable directory to hold nothing untracked, and an unreadable directory has the full folder's icon.

## Decision

- **The walks carry the failure as data.** `RecursionSection.ReadFailure` and `TreeLine.ReadFailure` hold the exception, so
  the walkers stay free of streams and messages; `EzaReadFailures` writes the lines and blocks, `EzaRowDetails` the tree's.
- **`FileSystemDirectorySource` takes the name and kind from the directory entry itself** (`FileSystemEnumerable`), because
  .NET's `EnumerateFileSystemInfos` throws on Linux for every entry of a directory that may not be searched.
- **`EzaHost.Directories` opens the directory source**, so the tests make a directory fail without changing access rights.
- The operating system's message comes from the running system, as for a missing FILE. The Linux x64 eza is built with musl,
  whose text differs from glibc's for a few errors (`I/O error` for `Input/output error`); that stays as the system says it.
- .NET reports a directory replaced by a file since it was listed as one that is not there, so on Linux snip gives error 2 where
  eza gives `Not a directory (os error 20)`. Telling them apart is not worth a second system call.

## Consequences

- `snip list` ends in an exception only for a defect, not for what a directory or entry answers.
