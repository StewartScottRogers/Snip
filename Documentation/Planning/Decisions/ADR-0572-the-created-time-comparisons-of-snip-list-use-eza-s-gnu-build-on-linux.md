# ADR-0572 â€” The created-time comparisons of snip list use eza's gnu build on Linux x86_64

- **Status:** Accepted
- **Date:** 2026-12-28
- **Decided by:** Claude under Stewart's delegation (BL-1005)

## Context

The pinned eza on Linux x86_64 is the musl release asset (`Get-UpstreamBinaries.ps1`). Measured with eza 0.23.5 in a Linux
container on overlayfs, where `stat` gives a birth time: the gnu build shows it under `-U`, the musl build shows `-`.
`snip list` shows it, as the gnu build does (ADR-0552, measured with that build). So the three created-time comparisons
passed where they ran the gnu build and failed in the Integration tests, which install the musl one.

## Decision

- **`snip list` keeps showing the birth time** with any C library that has `statx`. It is what eza's gnu build and the file
  system say, as `snip search --sort created` does where the musl `rg` cannot (BL-969).
- **Those comparisons run the gnu build** of the same pinned release on Linux x86_64, as `eza-gnu`
  (`SNIP_UPSTREAM_EZA_GNU`), with their arguments and byte comparison unchanged. Every other comparison keeps the musl build.
  Elsewhere the pinned eza is used as it is.
- The Integration runner downloads it with its SHA-256 recorded, like the other assets (ADR-0015). It is a second build of a
  release already approved, not another tool. Stewart approved the download on 2026-12-28.

## Consequences

The Linux runner downloads one more asset. A Linux x86_64 computer needs `Get-UpstreamBinaries.ps1` run again, or those
comparisons end Inconclusive. The difference from the musl build is a line in `KnownDifferences.txt`.
