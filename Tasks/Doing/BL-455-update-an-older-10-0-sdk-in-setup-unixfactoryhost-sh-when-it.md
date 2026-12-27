---
id: BL-455
title: Update an older 10.0 SDK in Setup-UnixFactoryHost.sh when it does not satisfy global.json
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Setup-UnixFactoryHost.sh]
requirement: none
created: 2026-12-21
completed:
---
# BL-455 — Update an older 10.0 SDK in Setup-UnixFactoryHost.sh when it does not satisfy global.json

## Goal

Running `Setup-UnixFactoryHost.sh` on a host whose only .NET 10 SDK is older than the one `global.json` pins leaves an SDK that satisfies the pin.

## Context

Found by BL-450, which moved the pin to 10.0.405. `dotnet_has_sdk` accepts any SDK whose version starts with the pinned major and minor (`10.0.`), so a host with 10.0.401 skips the install, and `dotnet` then refuses to run in the repository because `rollForward: latestFeature` never rolls back. A host with no 10.0 SDK is right already: the 10.0 channel installs the newest. `dotnet --version`, run in the repository, exits non-zero when no installed SDK satisfies `global.json`.

## Acceptance criteria

- [ ] `Setup-UnixFactoryHost.sh` decides whether to install by whether an installed SDK satisfies `global.json`, not by its major and minor version alone.
- [ ] `bash -n Setup-UnixFactoryHost.sh` exits 0, and Notes record the SDK check's answer on a host or container with an SDK older than the pin and on one that satisfies it.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 83844501 94542a31.
