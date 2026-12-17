# ADR-0019 — fd's owner filter resolves names through the C library behind a lookup seam

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation (BL-043)

## Context

fd 10.5.2's `-o`/`--owner` takes `user`, `:group` or `user:group`, each a number or a name and
optionally preceded by `!`. It exists only on Unix. fd resolves names with the system's
`getpwnam`/`getgrnam`; the base class library has no API for that. Coverage is measured on
Windows, where those functions do not exist, and unit tests must not depend on the machine's
accounts.

## Decision

- `OwnerFilter.TryParse` ports fd's parsing exactly, as measured on Linux with the pinned
  release: at most one `:`; an empty half is not checked, and `""` or `":"` give no filter; a
  leading `!` negates; a half is a number when Rust's `u32` parse accepts it (one optional `+`,
  ASCII digits, at most 4294967295, so `00` and `+0` are numbers), else a name. Its errors are
  fd's own reasons (`'x' is not a recognized user name`, `more than one ':' present ...`); the
  command wraps them in clap's frame.
- Names are looked up through `IAccountLookup`. `UnixAccountLookup` calls libc's `getpwnam` and
  `getgrnam` by P/Invoke (BCL only, AOT-safe `DllImport` with UTF-8 strings) and reads
  `pw_uid`/`gr_gid`, which follow two pointers as 32-bit ids on both Linux and macOS. It is
  `[ExcludeFromCodeCoverage]` with a justification, as `Snip.Walk`'s `UnixFollowedFile` is.
- `FilterEntry` carries optional `UserId` and `GroupId`; an entry whose owner is unknown passes
  no owner check.

## Consequences

Parsing and matching are fully unit tested on every platform with a fake lookup. The libc call is
exercised only on Linux and macOS, by whatever later test runs the command there.
