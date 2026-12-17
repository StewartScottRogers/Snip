# ADR-0015 — Download the pinned upstream binaries from their GitHub releases

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Stewart ("let lanes download the pinned releases"); the mechanism by Claude under
  Stewart's delegation

## Context

The oracle is the pinned upstream release (`UpstreamVersions.json`), but nothing put those binaries
on a machine: `Set-DifferentialEnvironment.ps1` only finds them, and lanes may not run `gh release`.
BL-001 (fd intake) blocked because fd 10.5.2 could not be measured.

## Decision

`Get-UpstreamBinaries.ps1` at the root downloads each pinned release's asset for this operating
system and processor straight from `github.com/<repo>/releases/download/<tag>/<asset>` over HTTPS
(no `gh`, no sign-in), unpacks it, and copies the executable into a cache outside the repository
(`%LOCALAPPDATA%\Snip\upstream\bin`, or `~/.cache/snip/upstream/bin`). Each asset's SHA-256 is
recorded on first download and a later download that differs throws (trust on first use, as
`Gap/Tools/Get-UpstreamRelease.ps1` does for source). Lanes and interactive sessions run it, then
point `Set-DifferentialEnvironment.ps1 -UpstreamDirectory` at the cache.

Not downloaded: duff (no release, only a source tag), csvkit (a Python package installed with pip;
lanes run no Python) and eza on macOS (no binary published). Their differential tests end
Inconclusive until a separate decision supplies them.

## Consequences

Good: any lane, on Windows, Linux or macOS, can measure eight of the ten upstreams with one command,
and a release asset that changes under its tag is caught. Bad: the first run needs the network and
about 60 MB; duff and csvkit still need a supply decision before their ports can be differentially
tested.
