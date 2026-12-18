---
id: BL-269
title: Add a managed NuGet debugging integration test for symbols and Source Link
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-264, BL-265]
touches: [Hosts/Api/Snip.Api.Debugging.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-269 — Add a managed NuGet debugging integration test for symbols and Source Link

## Goal

An integration test packs `Snippy.Snip.Api`, consumes it from a normal managed app, and proves symbols resolve from the package and Source Link maps its documents to the repository.

## Context

Delivers requirement items 2 and 7 Test A and the "managed debugging integration test" deliverable (full text in BL-264's Context); design in BL-264's ADR; package config from BL-265. Independent of the Native AOT test (BL-267): separate project, separate fixture, so Test A never substitutes for Test B.

Create `Hosts/Api/Snip.Api.Debugging.IntegrationTests` with `.claude/skills/new-project/SKILL.md` (`.IntegrationTests`, `[TestCategory("Integration")]`, added to `Snip.slnx`). The test packs `Hosts/Api/Snip.Api` with `ContinuousIntegrationBuild=true` into a temp feed, then restores a tiny temp consumer (own `NuGet.config` with only the temp feed) and builds it. It reads the packages with `System.IO.Compression.ZipFile` and `System.Reflection.Metadata` (BCL; no package).

## Acceptance criteria

- [x] `Snip.Api.Debugging.IntegrationTests` is in `Snip.slnx`; all its tests carry `[TestCategory("Integration")]`.
- [x] Test `Snupkg_Exists_And_Pdb_Id_Matches_Every_Assembly`: for every managed `.dll` in the `.nupkg` (including the bundled Snip libraries) the `.snupkg` holds a portable PDB whose id equals the CodeView debug directory entry of the assembly (same GUID and stamp).
- [x] Test `Source_Link_Maps_Documents_To_The_Repository`: each of those PDBs has Source Link custom debug information (GUID CC110556-A091-4D38-9FEC-25AB9A351A6A) whose JSON has a mapping with a `https://raw.githubusercontent.com/` URL, and at least one document in the PDB (e.g. `SnipClient.cs`) resolves through that mapping to an URL that ends with its repository-relative path.
- [x] Test `Build_Is_Deterministic_And_Has_Repository_Metadata`: the nuspec has `<repository type="git" url=...` and a commit attribute, and two packs of the same commit give identical assembly hashes.
- [x] Test `Managed_Disassembly_Is_Available`: for `SnipClient.RunAsync` the assembly's method body (read through `MetadataReader`, `PEReader.GetMethodBody`) has non-zero IL and the PDB has sequence points for it, so a debugger can step and place breakpoints.
- [x] Test `Consumer_Builds_And_Runs`: the consumer (managed, not AOT) builds with zero warnings, runs and gets the `find` result for a temp directory it creates.
- [x] `dotnet test Hosts/Api/Snip.Api.Debugging.IntegrationTests --filter "TestCategory=Integration"` passes; `dotnet test --filter "TestCategory!=Integration"` passes; `dotnet build -warnaserror` is clean.

## Notes

BCL survey: System.Reflection.Metadata (MetadataReader, PEReader, DebugDirectory, custom debug information), System.IO.Compression, System.Diagnostics.Process, System.Text.Json for the Source Link document. Never invoke Visual Studio; real stepping is the manual task for Stewart.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 5bdb7db5 b83efbd1 e70b1d76 22e70230 0485cd15 b11c6c67 6619662e.
- 2026-12-17: Built `Hosts/Api/Snip.Api.Debugging.IntegrationTests` (in Snip.slnx, Hosts/Api folder). `PackedApi` packs `Hosts/Api/Snip.Api` twice into temp feeds, rebuild then release.yml's `dotnet pack -c Release -p:BundledProjectReferencesPrivateAssets=all` plus `-p:Version=0.0.0-debugtest -p:ContinuousIntegrationBuild=true`. `dotnet pack` has no `--no-incremental` and `--no-build` fails NETSDK1085 on the bundled references, so each pack follows a `dotnet build --no-incremental` with the same properties. The consumer is `Consumer/*.txt` (copied to a temp folder, own feed-only NuGet.config, packages restored into that folder), so the solution never builds it and no production gate or pack reaches it.
- 2026-12-17: Decision on ContinuousIntegrationBuild: the test packs with it set to true (not the local-path form), so a local run checks the same `/_/` source root and `raw.githubusercontent.com/StewartScottRogers/Snip/<git HEAD>/<path>` URLs a CI package has; asserting a local path would prove nothing about Source Link. Side effect: the Release outputs of the pack graph in the checkout are left built with the CI path map until the next `-c Release` build.
- 2026-12-17: Verified on win-x64: `dotnet test Hosts/Api/Snip.Api.Debugging.IntegrationTests --filter "TestCategory=Integration"` Passed 5 of 5 (about 70 s); `dotnet build -warnaserror` clean; fast tests green. The test reads the PDBs with System.Reflection.Metadata as Test-PackageSymbols.ps1 does (portable PDB id against the CodeView entry, Source Link custom debug information). It also checks every Snip assembly the consumer loads has its PDB in the .snupkg, and that the consumer's `find -e txt` lists exactly the .txt files of a temp tree it makes and deletes. `integration.yml` runs `dotnet test -c Release --filter TestCategory=Integration` over the whole solution on Windows, Linux and macOS, so it picks the project up with no change. Not claimed: breakpoints and stepping in a live debugger (BL-271, Stewart's manual check).
- 2026-12-17: Doing -> Done. Managed debugging integration test passes: .snupkg PDB ids match, Source Link maps to the repository, deterministic, IL and sequence points present, consumer runs.
