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
completed: 2026-12-26
---
# BL-455 — Update an older 10.0 SDK in Setup-UnixFactoryHost.sh when it does not satisfy global.json

## Goal

Running `Setup-UnixFactoryHost.sh` on a host whose only .NET 10 SDK is older than the one `global.json` pins leaves an SDK that satisfies the pin.

## Context

Found by BL-450, which moved the pin to 10.0.405. `dotnet_has_sdk` accepts any SDK whose version starts with the pinned major and minor (`10.0.`), so a host with 10.0.401 skips the install, and `dotnet` then refuses to run in the repository because `rollForward: latestFeature` never rolls back. A host with no 10.0 SDK is right already: the 10.0 channel installs the newest. `dotnet --version`, run in the repository, exits non-zero when no installed SDK satisfies `global.json`.

## Acceptance criteria

- [x] `Setup-UnixFactoryHost.sh` decides whether to install by whether an installed SDK satisfies `global.json`, not by its major and minor version alone.
- [x] `bash -n Setup-UnixFactoryHost.sh` exits 0, and Notes record the SDK check's answer on a host or container with an SDK older than the pin and on one that satisfies it.

## Notes

- The check is `dotnet --version` run in the repository. Without a `global.json` there (a failed clone) any SDK of the channel counts, as before. `hash -r` follows the install so the shell does not keep an older `dotnet`'s path.
- The whole script ran twice in each of two throwaway containers, against a copy of it and of `global.json` (pin 10.0.405):
  - `mcr.microsoft.com/dotnet/sdk:10.0.401` (older than the pin): `dotnet --version` exited 155 before. The first run installed the 10.0 channel into `~/.dotnet`; after it `~/.dotnet/dotnet` had 10.0.405 and `dotnet --version` exited 0. The second run installed no SDK.
  - `mcr.microsoft.com/dotnet/sdk:10.0.405` (satisfies it): `dotnet --version` exited 0 before, and neither run installed an SDK.
- Both ticked `.NET SDK 10.0`. Every run exited 1 because other checklist items were missing in a container with no logins.

## Log

- 2026-12-21: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 83844501 94542a31.
- 2026-12-26: Doing -> Done. Setup-UnixFactoryHost.sh now asks dotnet in the repository whether global.json is satisfied; tried in containers with SDK 10.0.401 and 10.0.405.
