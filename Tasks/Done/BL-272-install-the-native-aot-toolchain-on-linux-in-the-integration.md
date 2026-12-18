---
id: BL-272
title: Install the Native AOT toolchain on Linux in the Integration tests workflow
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-272 — Install the Native AOT toolchain on Linux in the Integration tests workflow

## Goal

On the Linux Integration tests job, `Snip.Api.AotConsumer.IntegrationTests` really publishes its consumer with Native AOT instead of ending Inconclusive for want of a platform linker.

## Context

BL-267 added `Hosts/Api/Snip.Api.AotConsumer.IntegrationTests`, which runs `dotnet publish -p:PublishAot=true` on a consumer app. Native AOT on Linux needs `clang` and `zlib1g-dev`. `.github/workflows/release.yml` installs them (`sudo apt-get update && sudo apt-get install -y clang zlib1g-dev`, step "Install the native toolchain", `if: runner.os == 'Linux'`), but `.github/workflows/integration.yml` does not, so the test's `InconclusiveWhenToolchainIsMissing` ("Platform linker not found") turns every Linux run Inconclusive.

## Acceptance criteria

- [x] `.github/workflows/integration.yml`'s `integration` job has a step named "Install the native toolchain", with `if: runner.os == 'Linux'`, running `sudo apt-get update && sudo apt-get install -y clang zlib1g-dev`, placed before the Build and test steps.
- [x] The workflow's header comment says why the step is there.
- [x] No other workflow file changes (`git diff --stat` names only integration.yml and this task).
- [x] `.github/workflows/integration.yml` parses as YAML.
- [x] `dotnet build` succeeds with no warnings.

## Notes

- macOS needs nothing: the runner's Xcode toolchain supplies clang and the linker.
- Windows needs nothing in the workflow: `PublishedConsumer.VswhereDirectory()` puts `C:\Program Files (x86)\Microsoft Visual Studio\Installer` on the publish's PATH itself (through `ProcessRunner.Run`'s `extraPath`), which is what release.yml's "Put vswhere on PATH" step does.
- integration.yml is not an audit guard file (only ci.yml is, in `.claude/hooks/guard-audit-paths.ps1` and `Audit/Guard/Test-AuditPathsUntouched.ps1`).
- The runner stays `ubuntu-latest`; release.yml's `ubuntu-22.04` is for the shipped binary's glibc floor, which a test does not need.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 095bd585 db07c409 51755505 bc597fe1 68810d81.
- 2026-12-17: Doing -> Done. The Linux Integration job installs clang and zlib1g-dev, so the Native AOT consumer test runs there
