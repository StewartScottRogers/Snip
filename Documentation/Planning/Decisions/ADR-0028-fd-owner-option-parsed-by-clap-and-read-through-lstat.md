# ADR-0028 — fd's -o/--owner is parsed at the command line and owner ids are read through the runtime's lstat shim

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-044)

## Context

fd 10.5.2 built for Unix takes `-o`/`--owner <user:group>`; fd for Windows does not know it.
fd hands the value to clap's `value_parser` (`OwnerFilter::from_str`), so an unknown name is a
clap error at parse time: `error: invalid value 'x' for '--owner <user:group>': 'x' is not a
recognized user name`, blank line, `For more information, try '--help'.`, exit 2 (measured on
Linux by BL-043), and `-o -1` is a missing value. The filter itself (`OwnerFilter`, ADR-0019) needs
each entry's user and group ids, which neither `Snip.Walk` nor the base class library exposes.

## Decision

- `Snip.Fd.Options` references `Snip.Fd.Filters` (same upstream, ADR-0004 allows it) and parses
  the value through `OwnerFilter.TryParse` while reading the command line, so its error comes in
  clap's order and frame. Each option's `Apply` receives an `IAccountLookup`; the public parser
  passes `UnixAccountLookup`, tests a fake. On a Windows build `-o`/`--owner` stays unknown.
- The owner ids are read in the fd port, not in `Snip.Walk`: `FdEntryInspector` already reads the
  disk for what fd's filters need (mode bits, times), so a shared-layer change for one port's
  filter is not needed. `UnixFileOwnerReader` calls the .NET runtime's own native shim,
  `SystemNative_LStat` in `libSystem.Native`, whose `FileStatus` holds two 32-bit fields and then
  the 32-bit user and group ids. The shim's layout is the same on Linux and macOS and on every
  architecture, unlike libc's `struct stat`, and the runtime ships it in every deployment (Native
  AOT links it directly). It does not follow a final symbolic link, as fd's walk metadata does not
  without `-L`.
- The ids are read only when an owner filter is set.

## Consequences

- No package; the BCL plus one P/Invoke into the runtime's own shim. Should a future runtime move
  `Uid`/`Gid` in `FileStatus`, the Unix test `Run_OwnerOnUnix_KeepsOnlyEntriesTheFilterMatches`
  fails on CI.
- `UnixFileOwnerReader` is excluded from coverage like `UnixAccountLookup`: coverage is measured
  on Windows only.
