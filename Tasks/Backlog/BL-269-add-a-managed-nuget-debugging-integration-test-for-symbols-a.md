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
completed:
---
# BL-269 — Add a managed NuGet debugging integration test for symbols and Source Link

## Goal

An integration test packs `Snippy.Snip.Api`, consumes it from a normal managed app, and proves symbols resolve from the package and Source Link maps its documents to the repository.

## Context

Delivers requirement items 2 and 7 Test A and the "managed debugging integration test" deliverable (full text in BL-264's Context); design in BL-264's ADR; package config from BL-265. Independent of the Native AOT test (BL-267): separate project, separate fixture, so Test A never substitutes for Test B.

Create `Hosts/Api/Snip.Api.Debugging.IntegrationTests` with `.claude/skills/new-project/SKILL.md` (`.IntegrationTests`, `[TestCategory("Integration")]`, added to `Snip.slnx`). The test packs `Hosts/Api/Snip.Api` with `ContinuousIntegrationBuild=true` into a temp feed, then restores a tiny temp consumer (own `NuGet.config` with only the temp feed) and builds it. It reads the packages with `System.IO.Compression.ZipFile` and `System.Reflection.Metadata` (BCL; no package).

## Acceptance criteria

- [ ] `Snip.Api.Debugging.IntegrationTests` is in `Snip.slnx`; all its tests carry `[TestCategory("Integration")]`.
- [ ] Test `Snupkg_Exists_And_Pdb_Id_Matches_Every_Assembly`: for every managed `.dll` in the `.nupkg` (including the bundled Snip libraries) the `.snupkg` holds a portable PDB whose id equals the CodeView debug directory entry of the assembly (same GUID and stamp).
- [ ] Test `Source_Link_Maps_Documents_To_The_Repository`: each of those PDBs has Source Link custom debug information (GUID CC110556-A091-4D38-9FEC-25AB9A351A6A) whose JSON has a mapping with a `https://raw.githubusercontent.com/` URL, and at least one document in the PDB (e.g. `SnipClient.cs`) resolves through that mapping to an URL that ends with its repository-relative path.
- [ ] Test `Build_Is_Deterministic_And_Has_Repository_Metadata`: the nuspec has `<repository type="git" url=...` and a commit attribute, and two packs of the same commit give identical assembly hashes.
- [ ] Test `Managed_Disassembly_Is_Available`: for `SnipClient.RunAsync` the assembly's method body (read through `MetadataReader`, `PEReader.GetMethodBody`) has non-zero IL and the PDB has sequence points for it, so a debugger can step and place breakpoints.
- [ ] Test `Consumer_Builds_And_Runs`: the consumer (managed, not AOT) builds with zero warnings, runs and gets the `find` result for a temp directory it creates.
- [ ] `dotnet test Hosts/Api/Snip.Api.Debugging.IntegrationTests --filter "TestCategory=Integration"` passes; `dotnet test --filter "TestCategory!=Integration"` passes; `dotnet build -warnaserror` is clean.

## Notes

BCL survey: System.Reflection.Metadata (MetadataReader, PEReader, DebugDirectory, custom debug information), System.IO.Compression, System.Diagnostics.Process, System.Text.Json for the Source Link document. Never invoke Visual Studio; real stepping is the manual task for Stewart.

## Log

- 2026-12-17: Created.
