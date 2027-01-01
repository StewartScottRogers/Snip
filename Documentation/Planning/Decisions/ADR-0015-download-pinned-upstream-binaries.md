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

## Which upstreams are compared where

Lanes and interactive sessions compare on their own computer with the cache above. On GitHub,
`.github/workflows/integration.yml` is the only workflow that installs an upstream (Stewart approved the
longer runs on 2026-12-23, BL-804, and on macOS gdu, BL-869, and jq, BL-814, on 2026-12-24):

| Job | Compared with the pinned release | Inconclusive |
|---|---|---|
| Linux | fd, ripgrep, fzf, gdu, eza (musl and, for the created time, gnu; ADR-0572), bat, jq, Miller | duff, csvkit |
| macOS | gdu, jq | the other eight |
| Windows | none | all ten |

A fresh runner would trust every asset on first use, so `.github/integration/Install-PinnedUpstreams.ps1`
holds each asset's expected SHA-256, one line per tool under the runner's system and processor, says where
each hash came from, and runs `Get-UpstreamBinaries.ps1 -RequireRecordedHash`: an asset without a line is not
downloaded, and one with another hash is not unpacked. A runner with another processor than the lines are for
is an error that says so. Moving a pin means changing that tool's line too; until then its tests end
Inconclusive there, as they do when its download fails. Each such tool gets an error annotation, and the other
tools are still compared. The end of the job's log lists the upstreams compared, the counts of each test
project and every test that passed, since a green job can hold failed comparisons.

A test of an upstream leaves out macOS only when it cannot run there, and says why: gdu's names that are not
UTF-8, which APFS refuses, and its terminal tests, which need util-linux's `script`.
Its test of a pipe, socket or device as a root still has to follow (BL-882). Two tests of jq leave macOS out because
its answer there is not measured: `halt_error` with a number no C `int` holds, and the real path of a module.

## Consequences

Good: any lane, on Windows, Linux or macOS, can measure eight of the ten upstreams with one command,
and a release asset that changes under its tag is caught. Bad: the first run needs the network and
about 60 MB; duff and csvkit still need a supply decision before their ports can be differentially
tested.
