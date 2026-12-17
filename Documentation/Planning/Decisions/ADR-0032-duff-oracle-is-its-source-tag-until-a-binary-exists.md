# ADR-0032 — duff's oracle is its 0.5.2 source tag until a binary built from it exists

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-021)

## Context

ADR-0002 makes the pinned upstream release the oracle, measured before any output text is
pinned. duff 0.5.2 publishes no release binary, only a source tag (ADR-0015), and the repository
builds no C. Its licence, zlib/libpng, was confirmed at that tag (ADR-0003) and allows reading
and translating the source.

## Decision

Until a duff 0.5.2 binary built from the tag is available to `Get-UpstreamBinaries.ps1`, the
`snip duplicates` port takes its option set, message text, output format and exit codes from the
0.5.2 tag's `src/` and `man/duff.1`, read literally (the `printf` and `error()` strings, the
`getopt` string, the `exit` calls). The inventory is `Documentation/Product/Upstreams/Duff.md`.
Differential tests for duff are still written and end Inconclusive until the binary exists.

## Consequences

- duff's part tasks can start now; nothing waits on a C toolchain.
- Output read from source is pinned with a unit test citing the source line, not a measurement.
- Behaviour that depends on the C library (`getopt`'s own diagnostic text, `strerror` text) is
  taken from glibc's, the platform duff is usually built on, and checked once a binary exists.
