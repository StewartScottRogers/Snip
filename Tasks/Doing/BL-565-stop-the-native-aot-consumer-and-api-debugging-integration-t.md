---
id: BL-565
title: Stop the Native AOT consumer and API debugging integration tests building into the same obj folder at once
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Api/Snip.Api.AotConsumer.IntegrationTests, Hosts/Api/Snip.Api.Debugging.IntegrationTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-565 — Stop the Native AOT consumer and API debugging integration tests building into the same obj folder at once

## Goal

`Snip.Api.AotConsumer.IntegrationTests` passes in the Linux job of the Integration tests workflow, as it does on Windows.

## Context

Seven of its 41 tests fail on Linux in every run checked (51196230820, 51196458621, 51202388635 and 51208386096); the job stays green because Integration failures do not fail the run. `PublishedConsumer.Create` fails at `dotnet pack` of `Snippy.Snip.Api`: CS0006, reference assemblies missing from `Shared/Globset/.../obj/Release/net10.0/ref` and `Shared/RustRegex/.../obj/Release/net10.0/ref`, then CS0234 and CS0246 in the projects that need them.

Likely cause, not yet proven: `dotnet test` on the solution runs test projects at the same time, and `PackedApi.cs` in `Snip.Api.Debugging.IntegrationTests` runs `dotnet build Hosts/Api/Snip.Api -c Release --no-incremental` in the same checkout, rewriting the `obj/Release` files that `PublishedConsumer.cs` packs from. Prove it first (each project alone, then both at once), then keep the two builds apart, for example with a separate artifacts path for each or a lock both take. The other test projects run from the same `bin/Release`, so a build that writes elsewhere is better than one that only waits.

## Acceptance criteria

- [ ] Running both test projects at the same time on Linux passes with no failed test, and the cause is stated in Notes with its evidence.
- [ ] A finished Integration tests run on `work/dark-factory` shows `Snip.Api.AotConsumer.IntegrationTests` and `Snip.Api.Debugging.IntegrationTests` with no failure on Linux; its run ID is in Notes.

## Notes

- Found while reading BL-552's CI run; BL-552 did not cause it.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b59fe244 a8b6031f.
