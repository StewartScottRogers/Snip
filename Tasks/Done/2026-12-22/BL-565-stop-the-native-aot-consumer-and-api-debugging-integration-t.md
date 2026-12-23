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
completed: 2026-12-22
---
# BL-565 — Stop the Native AOT consumer and API debugging integration tests building into the same obj folder at once

## Goal

`Snip.Api.AotConsumer.IntegrationTests` passes in the Linux job of the Integration tests workflow, as it does on Windows.

## Context

Seven of its 41 tests fail on Linux in every run checked (51196230820, 51196458621, 51202388635 and 51208386096); the job stays green because Integration failures do not fail the run. `PublishedConsumer.Create` fails at `dotnet pack` of `Snippy.Snip.Api`: CS0006, reference assemblies missing from `Shared/Globset/.../obj/Release/net10.0/ref` and `Shared/RustRegex/.../obj/Release/net10.0/ref`, then CS0234 and CS0246 in the projects that need them.

Likely cause, not yet proven: `dotnet test` on the solution runs test projects at the same time, and `PackedApi.cs` in `Snip.Api.Debugging.IntegrationTests` runs `dotnet build Hosts/Api/Snip.Api -c Release --no-incremental` in the same checkout, rewriting the `obj/Release` files that `PublishedConsumer.cs` packs from. Prove it first (each project alone, then both at once), then keep the two builds apart, for example with a separate artifacts path for each or a lock both take. The other test projects run from the same `bin/Release`, so a build that writes elsewhere is better than one that only waits.

## Acceptance criteria

- [x] Running both test projects at the same time on Linux passes with no failed test, and the cause is stated in Notes with its evidence.
- [x] A finished Integration tests run on `work/dark-factory` shows `Snip.Api.AotConsumer.IntegrationTests` and `Snip.Api.Debugging.IntegrationTests` with no failure on Linux; its run ID is in Notes.

## Notes

Closed on Integration tests run 51245945509 (Linux, commit 43dfd3e4 of work/dark-factory, run on its own branch feature/merge-candidate-43dfd3e4 so that newer pushes could not cancel it): Snip.Api.AotConsumer.IntegrationTests passed 41 of 41 and Snip.Api.Debugging.IntegrationTests 5 of 5; no project in the run failed.

- Found while reading BL-552's CI run; BL-552 did not cause it.
- **Cause, proven** in a Linux container (`dotnet/sdk:10.0.405`, 4 CPUs, whole solution built `-c Release`). Unfixed, each project alone passes (41 of 41 and 5 of 5); both at once fail the same seven AotConsumer tests as CI, in 2 runs of 2, with CS0006 for missing `obj/Release/net10.0/ref` assemblies and, in the second, MSB3030 for missing `bin/Release` files. Both projects rebuild every library of `Snip.Api` into the checkout, each with its own `-p:Version`, so they overwrite each other's files.
- **Fix:** both pass `--artifacts-path` in their own temporary folder. Linux, fixed: both at once pass in 2 runs of 2 (41 and 5), and the whole solution's Integration tests (`dotnet test -c Release --no-build`) exit 0 with no failed test. Sizes and times of every `bin` and `obj` file in the checkout were the same before and after the first pair, and before the second pair and after the whole run: 0 changed. Windows, both at once: 41 and 5 passed. The container had no upstream binaries, so the differential tests ended Inconclusive there.
- **`Build_Is_Deterministic_And_Has_Repository_Metadata`** (failed once, Linux run 51225550087, `Snip.Api.dll` differs) is the same clash, not a separate cause. With the unfixed command lines, 4 `Snip.Api` builds with nothing else running gave identical DLLs and PDBs. The 2 builds that overlapped the AotConsumer pack exited 0 but differed in 60 and 170 files, `Snip.Api.dll` among them, and 9 and 68 of their DLLs carried the pack's `0.0.0-aot` version: the build had compiled the other's generated `AssemblyInfo`. With separate artifacts folders neither can read the other's files. CI's log names only the first differing file, so that run's own stamp could not be checked.
- `PackedApi` uses one artifacts folder for both of its packs: the same library built into two different folders gave two different DLLs, because a PDB names generated sources by path.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b59fe244 a8b6031f.
- 2026-12-22: Doing -> Blocked. waiting for an Integration tests run on work/dark-factory that includes the fix; Claude can clear it
- 2026-12-22: Blocked -> Doing. Criteria at claim: b59fe244 a8b6031f.
- 2026-12-22: Doing -> Done. the AOT and debugging tests build in their own folders and pass together on Linux in CI
